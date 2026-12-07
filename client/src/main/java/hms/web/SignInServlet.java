package hms.web;

import hms.api.ApiException;
import hms.api.Models.PatientProfile;
import hms.api.Models.StaffProfile;
import hms.api.Models.Token;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;
import java.time.Instant;

@WebServlet(urlPatterns = {"/signin/patient", "/signin/staff"})
public final class SignInServlet extends Page {

    @Override
    protected void doGet(HttpServletRequest req, HttpServletResponse resp) throws IOException {
        redirect(req, resp, "/");
    }

    @Override
    protected void doPost(HttpServletRequest req, HttpServletResponse resp) throws ServletException, IOException {
        boolean patient = req.getServletPath().endsWith("/patient");
        req.setAttribute("tab", patient ? "patient" : "staff");
        try {
            SignedIn user = patient ? patient(req) : staff(req);
            if (user == null) {
                render(req, resp, "signin");
                return;
            }
            // A new session id at sign-in, so an id planted before sign-in is worthless.
            req.changeSessionId();
            req.getSession().setAttribute(SignedIn.ATTRIBUTE, user);
            redirect(req, resp, patient ? "/visits" : "/schedule");
        } catch (ApiException e) {
            req.setAttribute("error", e.getMessage());
            resp.setStatus(e.status() == 429 ? 429 : e.unreachable() ? 503 : 401);
            render(req, resp, "signin");
        }
    }

    private SignedIn patient(HttpServletRequest req) {
        String rawId = req.getParameter("patientId");
        String code = req.getParameter("accessCode");
        req.setAttribute("patientId", rawId);
        int id = number(rawId);
        if (id < 0 || code == null || code.isBlank()) {
            req.setAttribute("error", "Enter your patient number and the access code from your admission slip.");
            return null;
        }
        Token token = api().patientSignIn(id, code, req.getRemoteAddr());
        PatientProfile me = api().patientProfile(token.accessToken());
        return new SignedIn(SignedIn.Kind.PATIENT, me.id(), me.name(), null, token.accessToken(), expiry(token));
    }

    private SignedIn staff(HttpServletRequest req) {
        String userName = req.getParameter("userName");
        String password = req.getParameter("password");
        req.setAttribute("userName", userName);
        if (userName == null || userName.isBlank() || password == null || password.isEmpty()) {
            req.setAttribute("error", "Enter your user name and password.");
            return null;
        }
        Token token = api().staffSignIn(userName.trim(), password, req.getRemoteAddr());
        StaffProfile me = api().staffProfile(token.accessToken());
        return new SignedIn(SignedIn.Kind.STAFF, me.id(), me.name(), me.role(), token.accessToken(), expiry(token));
    }

    /** End the session a little before the API's token runs out. */
    private static Instant expiry(Token token) {
        return Instant.now().plusSeconds(Math.max(60, token.expiresIn() - 30));
    }
}
