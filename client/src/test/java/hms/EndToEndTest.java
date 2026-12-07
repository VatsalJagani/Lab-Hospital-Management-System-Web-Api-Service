package hms;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import hms.Browser.Page;
import org.junit.jupiter.api.AfterAll;
import org.junit.jupiter.api.Assumptions;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;

/**
 * Runs the client against the real API with its demo data. Skipped unless HMS_E2E_API names a
 * running API, as CI does:
 *
 * <pre>
 * HMS_E2E_API=http://127.0.0.1:5027 mvn verify
 * </pre>
 */
class EndToEndTest {
    /** The API's demo staff password (Hms.Api.Data.DemoData). */
    static final String DEMO_PASSWORD = "demo-hms-2027";
    static TestServer server;

    @BeforeAll
    static void start() throws Exception {
        String api = System.getProperty("hms.e2e.api", "");
        Assumptions.assumeTrue(api.startsWith("http"), "Set HMS_E2E_API to run the end-to-end tests");
        server = new TestServer(0, api);
    }

    @AfterAll
    static void stop() throws Exception {
        if (server != null) {
            server.close();
        }
    }

    @Test
    void patientReadsTheirRecords() {
        Browser b = new Browser(server);
        Page page = b.patient(1001, "demo 2027");
        assertEquals("/visits", page.path(), page.text());
        assertTrue(page.text().contains("Hello, Asha Verma"));
        page = b.get("/visits/1");
        assertTrue(page.text().contains("Total ₹7,740"), page.text());
        assertTrue(page.text().contains("Dr. Arjun Mehta"));
        assertEquals(404, b.get("/visits/9").status());
    }

    @Test
    void adminChangesAShiftAndEveryoneSeesIt() {
        Browser admin = new Browser(server);
        admin.staff("admin", DEMO_PASSWORD);
        assertEquals("Shift updated.", admin.post("/schedule", "place", "3", "shift", "2", "employee", "2").note());

        Browser nurse = new Browser(server);
        Page page = nurse.staff("ikhan", DEMO_PASSWORD);
        assertTrue(page.doc().select("table.schedule tr:contains(Operation theatre 1)").text().contains("Dr. Arjun Mehta"));
    }

    @Test
    void receptionReplacesACodeAndThePatientUsesIt() {
        Browser reception = new Browser(server);
        reception.staff("rjoshi", DEMO_PASSWORD);
        String code = reception.post("/access-codes", "patient", "1002").doc().select(".secret").text();
        assertTrue(code.matches("[A-Z2-9]{4}-[A-Z2-9]{4}"), code);

        Browser patient = new Browser(server);
        assertEquals(401, patient.patient(1002, "DEMO-2028").status(), "the old code stops working");
        assertTrue(patient.patient(1002, code).text().contains("Hello, Ravi Shah"));
    }

    @Test
    void guessingCodesLocksThePatientNumber() {
        Browser b = new Browser(server);
        for (int i = 0; i < 5; i++) {
            assertEquals(401, b.patient(7777, "GUESS-00" + i).status());
        }
        Page page = b.patient(7777, "GUESS-005");
        assertEquals(429, page.status());
        assertTrue(page.note().contains("15 minutes"));
    }
}
