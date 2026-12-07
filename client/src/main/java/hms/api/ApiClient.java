package hms.api;

import hms.api.Models.NewAccessCode;
import hms.api.Models.PatientCard;
import hms.api.Models.PatientProfile;
import hms.api.Models.PlaceSchedule;
import hms.api.Models.Problem;
import hms.api.Models.StaffMember;
import hms.api.Models.StaffProfile;
import hms.api.Models.Token;
import hms.api.Models.VisitDetail;
import hms.api.Models.VisitSummary;
import java.io.IOException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.time.Duration;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import tools.jackson.core.JacksonException;
import tools.jackson.core.type.TypeReference;
import tools.jackson.databind.DeserializationFeature;
import tools.jackson.databind.json.JsonMapper;

/**
 * Talks to the Hospital Management System API. Sign-in tokens stay on this server, in the
 * signed-in person's session; the browser never sees them.
 */
public final class ApiClient {
    private static final Duration TIMEOUT = Duration.ofSeconds(10);
    private static final JsonMapper JSON = JsonMapper.builder()
            .disable(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES)
            .build();

    private final URI base;
    private final HttpClient http;

    public ApiClient(String baseUrl) {
        String b = baseUrl.endsWith("/") ? baseUrl : baseUrl + "/";
        URI uri = URI.create(b);
        if (!"http".equals(uri.getScheme()) && !"https".equals(uri.getScheme())) {
            throw new IllegalArgumentException("HMS_API_URL must start with http:// or https://");
        }
        this.base = uri;
        this.http = HttpClient.newBuilder().connectTimeout(TIMEOUT)
                .followRedirects(HttpClient.Redirect.NEVER).build();
    }

    public URI base() {
        return base;
    }

    // Sign in. The visitor's address goes along so the API can count attempts per person.

    public Token patientSignIn(int patientId, String accessCode, String visitorAddress) {
        Map<String, Object> body = new HashMap<>();
        body.put("patientId", patientId);
        body.put("accessCode", accessCode);
        return send("POST", "api/auth/patient", null, body, visitorAddress, new TypeReference<Token>() { });
    }

    public Token staffSignIn(String userName, String password, String visitorAddress) {
        return send("POST", "api/auth/staff", null, Map.of("userName", userName, "password", password),
                visitorAddress, new TypeReference<Token>() { });
    }

    // Patient

    public PatientProfile patientProfile(String token) {
        return get("api/patient/me", token, new TypeReference<PatientProfile>() { });
    }

    public List<VisitSummary> visits(String token) {
        return get("api/patient/visits", token, new TypeReference<List<VisitSummary>>() { });
    }

    public VisitDetail visit(String token, int number) {
        return get("api/patient/visits/" + number, token, new TypeReference<VisitDetail>() { });
    }

    // Staff

    public StaffProfile staffProfile(String token) {
        return get("api/staff/me", token, new TypeReference<StaffProfile>() { });
    }

    public List<PlaceSchedule> places(String token) {
        return get("api/staff/places", token, new TypeReference<List<PlaceSchedule>>() { });
    }

    public List<StaffMember> employees(String token) {
        return get("api/staff/employees", token, new TypeReference<List<StaffMember>>() { });
    }

    public void setShift(String token, int placeId, int shift, Integer employeeId) {
        Map<String, Object> body = new HashMap<>();
        body.put("employeeId", employeeId);
        send("PUT", "api/staff/places/" + placeId + "/shifts/" + shift, token, body, null, null);
    }

    public PatientCard patient(String token, int patientId) {
        return get("api/staff/patients/" + patientId, token, new TypeReference<PatientCard>() { });
    }

    public NewAccessCode issueAccessCode(String token, int patientId) {
        return send("POST", "api/staff/patients/" + patientId + "/access-code", token, null, null,
                new TypeReference<NewAccessCode>() { });
    }

    private <T> T get(String path, String token, TypeReference<T> type) {
        return send("GET", path, token, null, null, type);
    }

    private <T> T send(String method, String path, String token, Object body, String visitorAddress,
            TypeReference<T> type) {
        HttpRequest.Builder request = HttpRequest.newBuilder(base.resolve(path)).timeout(TIMEOUT)
                .header("Accept", "application/json");
        if (token != null) {
            request.header("Authorization", "Bearer " + token);
        }
        if (visitorAddress != null && !visitorAddress.isBlank()) {
            request.header("X-Forwarded-For", visitorAddress);
        }
        if (body == null) {
            request.method(method, HttpRequest.BodyPublishers.noBody());
        } else {
            request.header("Content-Type", "application/json")
                    .method(method, HttpRequest.BodyPublishers.ofString(JSON.writeValueAsString(body)));
        }

        HttpResponse<String> response;
        try {
            response = http.send(request.build(), HttpResponse.BodyHandlers.ofString());
        } catch (IOException e) {
            throw new ApiException(0, "The hospital system isn't answering right now. Please try again in a minute.");
        } catch (InterruptedException e) {
            Thread.currentThread().interrupt();
            throw new ApiException(0, "The hospital system isn't answering right now. Please try again in a minute.");
        }

        int status = response.statusCode();
        if (status >= 200 && status < 300) {
            if (type == null || response.body().isEmpty()) {
                return null;
            }
            try {
                return JSON.readValue(response.body(), type);
            } catch (JacksonException e) {
                throw new ApiException(502, "The hospital system sent an answer this page can't read.");
            }
        }
        throw new ApiException(status, problemTitle(status, response.body()));
    }

    private static String problemTitle(int status, String body) {
        String title = null;
        try {
            Problem problem = JSON.readValue(body, Problem.class);
            title = problem == null ? null : problem.title();
        } catch (JacksonException e) {
            // Not a problem document; fall back below.
        }
        // Only the sign-in answers carry wording written for people. Anything else gets ours.
        return switch (status) {
            case 401 -> title != null && title.startsWith("That ") ? title : "Please sign in again.";
            case 403 -> "Your account can't do that.";
            case 404 -> "That record wasn't found.";
            case 429 -> title != null && title.startsWith("Too many") ? title
                    : "Too many attempts. Please wait a minute and try again.";
            case 400 -> "The hospital system didn't accept that change.";
            default -> "Something went wrong in the hospital system. Please try again.";
        };
    }
}
