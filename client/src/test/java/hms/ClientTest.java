package hms;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertNull;
import static org.junit.jupiter.api.Assertions.assertTrue;

import hms.Browser.Page;
import java.net.http.HttpResponse;
import org.jsoup.nodes.Document;
import org.junit.jupiter.api.AfterAll;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

class ClientTest {
    static FakeApi api;
    static TestServer server;
    Browser browser;

    @BeforeAll
    static void start() throws Exception {
        api = new FakeApi();
        server = new TestServer(0, api.url());
    }

    @AfterAll
    static void stop() throws Exception {
        server.close();
        api.close();
    }

    @BeforeEach
    void freshBrowser() {
        browser = new Browser(server);
        api.requests.clear();
        api.expired.clear();
    }

    // Sign-in

    @Test
    void signInPageOffersPatientAndStaff() {
        Page page = browser.get("/");
        assertEquals(200, page.status());
        Document doc = page.doc();
        assertEquals(1, doc.select("form[action=/signin/patient] input[name=patientId]").size());
        assertEquals("Staff", doc.select(".segmented a[href=/?as=staff]").text());

        Document staff = browser.get("/?as=staff").doc();
        assertEquals(1, staff.select("form[action=/signin/staff] input[type=password]").size());
    }

    @Test
    void patientSignsInAndSeesTheirVisits() {
        String before = browser.sessionId();
        Page page = browser.patient(1001, "DEMO-2027");
        assertEquals("/visits", page.path());
        assertTrue(page.text().contains("Hello, Asha Verma"), page.text());
        assertTrue(page.text().contains("Patient 1001"));
        assertEquals(2, page.doc().select(".visit-list li").size());
        assertTrue(page.text().contains("In hospital"));
        assertTrue(page.text().contains("₹7,740"), page.text());
        // Admission times are shown in the hospital's time zone (UTC+5:30 by default).
        assertTrue(page.text().contains("4 Dec 2026, 2:00 PM"), page.text());
        assertNotEquals(before, browser.sessionId(), "the session id must change at sign-in");
    }

    @Test
    void theApiTokenNeverReachesTheBrowser() {
        Page page = browser.patient(1001, "DEMO-2027");
        assertFalse(page.html().contains("patient-1001"));
        browser.cookies().forEach(c -> assertFalse(c.getValue().contains("patient-1001"), c.toString()));
        // ...but every API call after sign-in carries it.
        assertTrue(api.requests("GET", "/api/patient/").stream().allMatch(r -> "Bearer patient-1001".equals(r.authorization())));
    }

    @Test
    void signInPassesTheVisitorsAddressSoTheApiCanCountAttemptsPerPerson() {
        browser.patient(1001, "DEMO-2027");
        assertEquals("127.0.0.1", api.requests("POST", "/api/auth/patient").getFirst().forwardedFor());
        // Other calls don't need it.
        assertNull(api.requests("GET", "/api/patient/visits").getFirst().forwardedFor());
    }

    @Test
    void aWrongCodeShowsTheApisMessageAndKeepsThePatientNumber() {
        Page page = browser.patient(1001, "WRONG-0000");
        assertEquals(401, page.status());
        assertEquals("That patient number and access code don't match.", page.note());
        assertEquals("1001", page.doc().select("input[name=patientId]").val());
        assertEquals("", page.doc().select("input[name=accessCode]").val());
    }

    @Test
    void aLockedPatientNumberIsExplained() {
        Page page = browser.patient(1003, "WHATEVER");
        assertEquals(429, page.status());
        assertTrue(page.note().contains("15 minutes"));
    }

    @Test
    void emptyFormsAreCaughtBeforeCallingTheApi() {
        Page page = browser.post("/signin/patient", "patientId", "12ab", "accessCode", "");
        assertTrue(page.note().startsWith("Enter your patient number"));
        assertTrue(browser.post("/signin/staff", "userName", " ", "password", "").note().startsWith("Enter your user name"));
        assertTrue(api.requests("POST", "/api/auth").isEmpty());
    }

    @Test
    void staffSignInWithAWrongPasswordFails() {
        Page page = browser.post("/signin/staff", "userName", "admin", "password", "nope");
        assertEquals(401, page.status());
        assertEquals("That user name and password don't match.", page.note());
        assertEquals("admin", page.doc().select("input[name=userName]").val());
    }

    @Test
    void signOutEndsTheSession() {
        browser.patient(1001, "DEMO-2027");
        Page page = browser.post("/signout");
        assertEquals("/", page.path());
        assertTrue(page.note().contains("signed out"));
        assertEquals("/", browser.get("/visits").path());
    }

    // Patient pages

    @Test
    void visitDetailShowsTreatmentLabsMedicinesAndBill() {
        browser.patient(1001, "DEMO-2027");
        Page page = browser.get("/visits/1");
        assertEquals(200, page.status());
        String text = page.text();
        assertTrue(text.contains("Dr. Arjun Mehta"));
        assertTrue(text.contains("Rest and plenty of fluids."));
        assertTrue(text.contains("White cells 11.2 thousand/µL"), text);
        assertFalse(text.contains("PSA"), "tests that weren't done are left out");
        assertTrue(text.contains("Amoxicillin 500 mg x 15"));
        assertTrue(text.contains("Total ₹7,740"), text);
        assertFalse(text.contains("Operation"), "zero lines are left off the bill");
    }

    @Test
    void anOpenVisitSaysSo() {
        browser.patient(1001, "DEMO-2027");
        String text = browser.get("/visits/2").text();
        assertTrue(text.contains("Still in hospital"));
        assertTrue(text.contains("The bill is made at discharge."));
    }

    @Test
    void unknownVisitsAreNotFound() {
        browser.patient(1001, "DEMO-2027");
        assertEquals(404, browser.get("/visits/3").status());
        assertEquals(404, browser.get("/visits/abc").status());
        assertEquals(404, browser.get("/visits/-1").status());
    }

    @Test
    void namesFromTheApiAreEscaped() {
        Page page = browser.patient(1004, "DEMO-2029");
        assertFalse(page.html().contains("<script>alert(1)</script>"));
        assertTrue(page.html().contains("&lt;script&gt;"));
        assertTrue(page.text().contains("No visits yet."));
    }

    @Test
    void pagesNeedASignIn() {
        for (String path : new String[] {"/visits", "/visits/1", "/schedule", "/access-codes"}) {
            Page page = browser.get(path);
            assertEquals("/", page.path(), path);
            assertTrue(page.note().contains("Please sign in first."), path);
        }
    }

    @Test
    void anExpiredApiTokenSignsThePersonOut() {
        browser.patient(1001, "DEMO-2027");
        api.expired.add("patient-1001");
        Page page = browser.get("/visits/1");
        assertEquals("/", page.path());
        assertTrue(page.note().contains("Please sign in again."));
        assertEquals("/", browser.get("/visits").path());
    }

    @Test
    void patientsCannotOpenStaffPagesAndStaffCannotOpenPatientPages() {
        browser.patient(1001, "DEMO-2027");
        assertEquals(403, browser.get("/schedule").status());
        assertEquals(403, browser.get("/access-codes").status());

        Browser staff = new Browser(server);
        staff.staff("mpatel");
        assertEquals(403, staff.get("/visits").status());
    }

    // Staff pages

    @Test
    void staffSeeTheScheduleReadOnly() {
        Page page = browser.staff("mpatel");
        assertEquals("/schedule", page.path());
        Document doc = page.doc();
        assertEquals(2, doc.select("table.schedule tbody tr").size());
        assertEquals(0, doc.select("table.schedule select").size(), "only admins get the pickers");
        assertTrue(doc.select("table.schedule").text().contains("Meera Patel"));
        assertEquals(3, doc.select(".badge-warn").size(), "empty shifts are flagged");
        assertEquals(0, doc.select("a[href=/access-codes]").size());
        assertEquals(403, browser.post("/schedule", "place", "1", "shift", "1", "employee", "5").status());
        assertTrue(api.requests("PUT", "/api/staff/places").isEmpty());
    }

    @Test
    void adminChangesAShift() {
        Page page = browser.staff("admin");
        Document doc = page.doc();
        assertEquals(6, doc.select("table.schedule select").size());
        assertEquals("4", doc.select("select[aria-label=Shift 1 at General ward A] option[selected]").val());

        page = browser.post("/schedule", "place", "2", "shift", "2", "employee", "5");
        assertEquals("Shift updated.", page.note());
        FakeApi.Request put = api.requests("PUT", "/api/staff/places/2/shifts/2").getFirst();
        assertEquals("5", FakeApi.field(put.body(), "employeeId"));

        page = browser.post("/schedule", "place", "2", "shift", "1", "employee", "");
        assertEquals("Shift cleared.", page.note());
        assertEquals("null", FakeApi.field(api.requests("PUT", "/api/staff/places/2/shifts/1").getFirst().body(), "employeeId"));
    }

    @Test
    void shiftChangesAreChecked() {
        browser.staff("admin");
        assertTrue(browser.post("/schedule", "place", "1", "shift", "4", "employee", "5").note().contains("didn't make sense"));
        assertTrue(browser.post("/schedule", "place", "x", "shift", "1", "employee", "5").note().contains("didn't make sense"));
        assertTrue(api.requests("PUT", "/api/staff").isEmpty());
        assertEquals("The hospital system didn't accept that change.",
                browser.post("/schedule", "place", "1", "shift", "3", "employee", "99").note());
    }

    @Test
    void receptionIssuesAnAccessCodeShownOnce() {
        browser.staff("rjoshi");
        Page page = browser.get("/access-codes?patient=1002");
        assertTrue(page.text().contains("Ravi Shah"));
        assertTrue(page.doc().select("form[data-confirm]").attr("data-confirm").contains("stop working"));

        page = browser.post("/access-codes", "patient", "1002");
        assertEquals("/access-codes", page.path());
        assertEquals("WXYZ-2345", page.doc().select(".secret").text());
        assertTrue(page.note().contains("Ravi Shah"));
        assertEquals("", browser.get("/access-codes").doc().select(".secret").text(), "shown once");
    }

    @Test
    void lookingUpAnUnknownPatientSaysSo() {
        browser.staff("rjoshi");
        assertEquals("No patient has number 9.", browser.get("/access-codes?patient=9").note());
        assertEquals("A patient number is digits only.", browser.get("/access-codes?patient=9x").note());
    }

    @Test
    void nursesCannotIssueCodes() {
        browser.staff("mpatel");
        assertEquals(403, browser.get("/access-codes").status());
        assertEquals(403, browser.post("/access-codes", "patient", "1002").status());
        assertTrue(api.requests("POST", "/api/staff/patients").isEmpty());
    }

    // Protections

    @Test
    void postsWithoutTheFormTokenAreRefused() {
        assertEquals(403, browser.postRaw("/signin/patient", "patientId", "1001", "accessCode", "DEMO-2027").status());
        assertTrue(api.requests("POST", "/api/auth").isEmpty());

        browser.staff("admin");
        assertEquals(403, browser.postRaw("/schedule", "place", "1", "shift", "1", "employee", "5", "csrf", "forged").status());
        assertEquals(403, browser.postRaw("/signout").status());
    }

    @Test
    void everyPageCarriesSecurityHeaders() {
        for (String path : new String[] {"/", "/nope", "/assets/app.css"}) {
            HttpResponse<String> r = browser.raw("GET", path, null);
            assertTrue(r.headers().firstValue("Content-Security-Policy").orElse("").contains("frame-ancestors 'none'"), path);
            assertEquals("nosniff", r.headers().firstValue("X-Content-Type-Options").orElse(""), path);
            assertEquals("DENY", r.headers().firstValue("X-Frame-Options").orElse(""), path);
        }
        assertEquals("no-store", browser.raw("GET", "/", null).headers().firstValue("Cache-Control").orElse(""));
    }

    @Test
    void theSessionCookieIsHttpOnly() {
        HttpResponse<String> r = browser.raw("GET", "/", null);
        String cookie = r.headers().firstValue("Set-Cookie").orElse("");
        assertTrue(cookie.contains("HttpOnly"), cookie);
        assertTrue(cookie.contains("SameSite=Lax"), cookie);
    }

    @Test
    void errorPagesAreFriendly() {
        Page page = browser.get("/nope");
        assertEquals(404, page.status());
        assertTrue(page.text().contains("Not found"));
    }

    @Test
    void anApiThatIsDownGetsAPlainMessage() throws Exception {
        try (TestServer offline = new TestServer(0, "http://127.0.0.1:9")) {
            Browser b = new Browser(offline);
            Page page = b.patient(1001, "DEMO-2027");
            assertEquals(503, page.status());
            assertTrue(page.note().contains("isn't answering"), page.note());
        } finally {
            System.setProperty("HMS_API_URL", api.url());
        }
    }
}
