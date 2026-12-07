package hms;

import com.sun.net.httpserver.HttpExchange;
import com.sun.net.httpserver.HttpServer;
import java.io.IOException;
import java.io.OutputStream;
import java.net.InetSocketAddress;
import java.nio.charset.StandardCharsets;
import java.util.List;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.CopyOnWriteArrayList;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * Stands in for the .NET API in the client's tests, with canned answers in the API's own JSON
 * shapes, and a record of every request so tests can check what the client sent.
 */
public final class FakeApi implements AutoCloseable {
    public static final String PASSWORD = "pw-for-tests";

    public record Request(String method, String path, String authorization, String forwardedFor, String body) {
    }

    private final HttpServer server;
    public final List<Request> requests = new CopyOnWriteArrayList<>();
    /** Tokens the API should now refuse, as if they had run out. */
    public final Set<String> expired = ConcurrentHashMap.newKeySet();

    public FakeApi() throws IOException {
        server = HttpServer.create(new InetSocketAddress("127.0.0.1", 0), 0);
        server.createContext("/", this::handle);
        server.start();
    }

    public String url() {
        return "http://127.0.0.1:" + server.getAddress().getPort();
    }

    public List<Request> requests(String method, String pathPrefix) {
        return requests.stream().filter(r -> r.method().equals(method) && r.path().startsWith(pathPrefix)).toList();
    }

    @Override
    public void close() {
        server.stop(0);
    }

    private void handle(HttpExchange x) throws IOException {
        String body = new String(x.getRequestBody().readAllBytes(), StandardCharsets.UTF_8);
        String auth = x.getRequestHeaders().getFirst("Authorization");
        String path = x.getRequestURI().getPath();
        String method = x.getRequestMethod();
        requests.add(new Request(method, path, auth, x.getRequestHeaders().getFirst("X-Forwarded-For"), body));
        String token = auth != null && auth.startsWith("Bearer ") ? auth.substring(7) : null;

        if (method.equals("POST") && path.equals("/api/auth/patient")) {
            String id = field(body, "patientId");
            String code = field(body, "accessCode");
            if ("1003".equals(id)) {
                send(x, 429, problem("Too many wrong attempts. Try again in 15 minutes.", 429));
            } else if (("1001".equals(id) && "DEMO-2027".equals(code)) || ("1004".equals(id) && "DEMO-2029".equals(code))) {
                send(x, 200, tokenJson("patient-" + id));
            } else {
                send(x, 401, problem("That patient number and access code don't match.", 401));
            }
            return;
        }
        if (method.equals("POST") && path.equals("/api/auth/staff")) {
            String user = field(body, "userName");
            if (Set.of("admin", "mpatel", "rjoshi").contains(user) && PASSWORD.equals(field(body, "password"))) {
                send(x, 200, tokenJson("staff-" + user));
            } else {
                send(x, 401, problem("That user name and password don't match.", 401));
            }
            return;
        }

        if (token == null || expired.contains(token)) {
            send(x, 401, "");
            return;
        }
        if (path.startsWith("/api/patient/")) {
            if (!token.startsWith("patient-")) {
                send(x, 403, "");
                return;
            }
            String id = token.substring("patient-".length());
            switch (path) {
                case "/api/patient/me" -> send(x, 200, id.equals("1004")
                        ? "{\"id\":1004,\"name\":\"<script>alert(1)</script> Test\",\"gender\":\"X\",\"birthDate\":null,\"city\":null,\"registeredOn\":\"2026-01-02\"}"
                        : "{\"id\":1001,\"name\":\"Asha Verma\",\"gender\":\"F\",\"birthDate\":\"1988-04-12\",\"city\":\"Ahmedabad\",\"registeredOn\":\"2025-11-02\"}");
                case "/api/patient/visits" -> send(x, 200, id.equals("1004") ? "[]" : """
                        [{"number":2,"room":112,"admittedAt":"2026-12-04T08:30:00Z","dischargedAt":null,"billed":0,"labReports":1},
                         {"number":1,"room":204,"admittedAt":"2025-11-22T03:30:00Z","dischargedAt":"2025-11-25T05:30:00Z","billed":7740.0,"labReports":1,"futureField":true}]""");
                case "/api/patient/visits/1" -> send(x, 200, """
                        {"number":1,"room":204,"admittedAt":"2025-11-22T03:30:00Z","dischargedAt":"2025-11-25T05:30:00Z","admittedBy":"Rohan Joshi","billed":7740.0,
                         "bills":[{"date":"2025-11-25","doctorFee":1500.0,"roomFee":4500.0,"labFee":900.0,"medicineFee":640.0,"operationFee":0.0,"otherFee":200.0,"total":7740.0}],
                         "labReports":[{"date":"2025-11-23","glucose":92,"hemoglobin":12.8,"rbc":4.5,"wbc":11.2,"afp":null,"hcg":null,"psa":null,"notes":"White cells a little high.","cost":900}],
                         "treatments":[{"date":"2025-11-22","doctor":"Dr. Arjun Mehta","medicines":"Amoxicillin 500 mg","labTests":"Blood count","advice":"Rest and plenty of fluids."}],
                         "medicines":[{"date":"2025-11-22","description":"Amoxicillin 500 mg x 15","cost":240}]}""");
                case "/api/patient/visits/2" -> send(x, 200, """
                        {"number":2,"room":112,"admittedAt":"2026-12-04T08:30:00Z","dischargedAt":null,"admittedBy":"Rohan Joshi","billed":0,
                         "bills":[],"labReports":[],"treatments":[],"medicines":[]}""");
                default -> send(x, 404, "");
            }
            return;
        }
        if (path.startsWith("/api/staff/")) {
            if (!token.startsWith("staff-")) {
                send(x, 403, "");
                return;
            }
            String user = token.substring("staff-".length());
            String role = switch (user) {
                case "admin" -> "Admin";
                case "rjoshi" -> "Reception";
                default -> "Nurse";
            };
            Matcher shift = Pattern.compile("/api/staff/places/(\\d+)/shifts/(\\d+)").matcher(path);
            Matcher patient = Pattern.compile("/api/staff/patients/(\\d+)(/access-code)?").matcher(path);
            if (path.equals("/api/staff/me")) {
                send(x, 200, "{\"id\":1,\"name\":\"" + user + " name\",\"role\":\"" + role + "\"}");
            } else if (path.equals("/api/staff/places")) {
                send(x, 200, """
                        [{"id":1,"kind":"Ward","name":"General ward A","shift1":{"id":4,"name":"Meera Patel"},"shift2":{"id":5,"name":"Imran Khan"},"shift3":null},
                         {"id":2,"kind":"ICU","name":"ICU","shift1":{"id":2,"name":"Dr. Arjun Mehta"},"shift2":null,"shift3":null}]""");
            } else if (path.equals("/api/staff/employees")) {
                send(x, 200, "[{\"id\":2,\"name\":\"Dr. Arjun Mehta\",\"role\":\"Doctor\"},{\"id\":4,\"name\":\"Meera Patel\",\"role\":\"Nurse\"},{\"id\":5,\"name\":\"Imran Khan\",\"role\":\"Nurse\"}]");
            } else if (method.equals("PUT") && shift.matches()) {
                if (!role.equals("Admin")) {
                    send(x, 403, "");
                } else if (shift.group(2).equals("3") && body.contains("\"employeeId\":99")) {
                    send(x, 400, "{\"title\":\"One or more validation errors occurred.\",\"status\":400}");
                } else {
                    send(x, 204, "");
                }
            } else if (patient.matches()) {
                if (role.equals("Nurse")) {
                    send(x, 403, "");
                } else if (!patient.group(1).equals("1002")) {
                    send(x, 404, "");
                } else if (patient.group(2) != null && method.equals("POST")) {
                    send(x, 200, "{\"patientId\":1002,\"accessCode\":\"WXYZ-2345\"}");
                } else {
                    send(x, 200, "{\"id\":1002,\"name\":\"Ravi Shah\",\"registeredOn\":\"2026-11-07\",\"hasAccessCode\":true}");
                }
            } else {
                send(x, 404, "");
            }
            return;
        }
        send(x, 404, "");
    }

    private static String tokenJson(String token) {
        return "{\"tokenType\":\"Bearer\",\"accessToken\":\"" + token + "\",\"expiresIn\":3600,\"refreshToken\":\"r\"}";
    }

    private static String problem(String title, int status) {
        return "{\"type\":\"about:blank\",\"title\":\"" + title + "\",\"status\":" + status + "}";
    }

    /** Good enough for the flat JSON objects the client sends. */
    static String field(String json, String name) {
        Matcher m = Pattern.compile("\"" + name + "\"\\s*:\\s*(\"((?:[^\"\\\\]|\\\\.)*)\"|[-0-9.]+|null)").matcher(json);
        if (!m.find()) {
            return null;
        }
        return m.group(2) != null ? m.group(2) : m.group(1);
    }

    private static void send(HttpExchange x, int status, String body) throws IOException {
        byte[] bytes = body.getBytes(StandardCharsets.UTF_8);
        if (!body.isEmpty()) {
            x.getResponseHeaders().set("Content-Type", status >= 400 ? "application/problem+json" : "application/json");
        }
        x.sendResponseHeaders(status, bytes.length == 0 ? -1 : bytes.length);
        if (bytes.length > 0) {
            try (OutputStream out = x.getResponseBody()) {
                out.write(bytes);
            }
        }
        x.close();
    }
}
