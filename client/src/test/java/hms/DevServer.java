package hms;

/**
 * Runs the client on http://127.0.0.1:8080 against an API that is already running:
 *
 * <pre>
 * HMS_API_URL=http://localhost:5027 mvn -q test-compile exec:exec
 * </pre>
 */
public final class DevServer {
    private DevServer() {
    }

    public static void main(String[] args) throws Exception {
        String api = System.getenv().getOrDefault("HMS_API_URL", "http://localhost:5027");
        try (TestServer server = new TestServer(Integer.parseInt(System.getenv().getOrDefault("PORT", "8080")), api)) {
            System.out.println("Hospital Portal is running at " + server.url("/") + " using the API at " + api);
            Thread.currentThread().join();
        }
    }
}
