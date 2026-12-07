package hms;

import java.io.IOException;
import java.net.CookieManager;
import java.net.HttpCookie;
import java.net.URI;
import java.net.URLEncoder;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.List;
import java.util.StringJoiner;
import org.jsoup.Jsoup;
import org.jsoup.nodes.Document;

/** A tiny browser for the tests: keeps cookies, follows redirects, and fills in the form token. */
public final class Browser {
    private final TestServer server;
    private final CookieManager cookies = new CookieManager();
    private final HttpClient http;

    public Browser(TestServer server) {
        this.server = server;
        this.http = HttpClient.newBuilder().cookieHandler(cookies).followRedirects(HttpClient.Redirect.NEVER).build();
    }

    public record Page(int status, String path, String html, java.net.http.HttpHeaders headers) {
        public Document doc() {
            return Jsoup.parse(html);
        }

        public String note() {
            return doc().select(".note").text();
        }

        public String text() {
            return doc().text();
        }
    }

    public HttpResponse<String> raw(String method, String path, String body) {
        HttpRequest.Builder b = HttpRequest.newBuilder(URI.create(server.url(path)));
        if (body == null) {
            b.method(method, HttpRequest.BodyPublishers.noBody());
        } else {
            b.header("Content-Type", "application/x-www-form-urlencoded")
                    .method(method, HttpRequest.BodyPublishers.ofString(body));
        }
        try {
            return http.send(b.build(), HttpResponse.BodyHandlers.ofString());
        } catch (IOException e) {
            throw new IllegalStateException(e);
        } catch (InterruptedException e) {
            Thread.currentThread().interrupt();
            throw new IllegalStateException(e);
        }
    }

    public Page get(String path) {
        return follow(raw("GET", path, null), path);
    }

    /** Posts the fields, adding the form token from the session. Pairs: name, value, name, value... */
    public Page post(String path, String... pairs) {
        List<String> all = new ArrayList<>(List.of(pairs));
        all.add("csrf");
        all.add(csrf());
        return postRaw(path, all.toArray(String[]::new));
    }

    public Page postRaw(String path, String... pairs) {
        return follow(raw("POST", path, form(pairs)), path);
    }

    private Page follow(HttpResponse<String> response, String path) {
        int hops = 0;
        while (response.statusCode() / 100 == 3 && hops++ < 5) {
            URI location = URI.create(response.headers().firstValue("Location").orElseThrow());
            path = location.getRawPath() + (location.getRawQuery() == null ? "" : "?" + location.getRawQuery());
            response = raw("GET", path, null);
        }
        return new Page(response.statusCode(), path, response.body(), response.headers());
    }

    /** Reads the form token from a page that has a form (the sign-in page, or the header's sign-out form). */
    public String csrf() {
        String token = Jsoup.parse(raw("GET", "/", null).body()).select("input[name=csrf]").attr("value");
        if (token.isEmpty()) {
            token = get("/").doc().select("input[name=csrf]").attr("value");
        }
        return token;
    }

    public Page patient(int id, String code) {
        return post("/signin/patient", "patientId", Integer.toString(id), "accessCode", code);
    }

    public Page staff(String user) {
        return staff(user, FakeApi.PASSWORD);
    }

    public Page staff(String user, String password) {
        return post("/signin/staff", "userName", user, "password", password);
    }

    public String sessionId() {
        return cookies.getCookieStore().getCookies().stream().filter(c -> c.getName().equals("JSESSIONID"))
                .map(HttpCookie::getValue).findFirst().orElse(null);
    }

    public List<HttpCookie> cookies() {
        return cookies.getCookieStore().getCookies();
    }

    static String form(String... pairs) {
        StringJoiner out = new StringJoiner("&");
        for (int i = 0; i + 1 < pairs.length; i += 2) {
            out.add(URLEncoder.encode(pairs[i], StandardCharsets.UTF_8) + "="
                    + URLEncoder.encode(pairs[i + 1] == null ? "" : pairs[i + 1], StandardCharsets.UTF_8));
        }
        return out.toString();
    }
}
