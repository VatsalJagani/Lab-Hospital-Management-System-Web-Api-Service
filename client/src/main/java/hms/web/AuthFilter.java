package hms.web;

import jakarta.servlet.FilterChain;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpFilter;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;
import java.time.Instant;

/**
 * Checks the form token on every POST, then who may open which pages:
 * /visits is for patients, /schedule for staff, /access-codes for admin and reception.
 */
public final class AuthFilter extends HttpFilter {

    @Override
    protected void doFilter(HttpServletRequest req, HttpServletResponse resp, FilterChain chain)
            throws IOException, ServletException {
        String path = req.getServletPath();
        if (path.startsWith("/assets/") || path.equals("/favicon.svg")) {
            chain.doFilter(req, resp);
            return;
        }
        if ("POST".equals(req.getMethod()) && !Csrf.valid(req)) {
            resp.sendError(HttpServletResponse.SC_FORBIDDEN, "This form has expired. Go back, reload the page and try again.");
            return;
        }

        HttpSession session = req.getSession(false);
        SignedIn user = session == null ? null : (SignedIn) session.getAttribute(SignedIn.ATTRIBUTE);
        if (user != null && user.expires().isBefore(Instant.now())) {
            Page.signOut(req, new Flash("info", "You were signed out after a while without activity. Please sign in again.", null));
            user = null;
        }

        boolean patientPage = path.equals("/visits");
        boolean staffPage = path.equals("/schedule") || path.equals("/access-codes");
        if ((patientPage || staffPage) && user == null) {
            if (req.getSession().getAttribute(Flash.ATTRIBUTE) == null) {
                req.getSession().setAttribute(Flash.ATTRIBUTE, new Flash("info", "Please sign in first.", null));
            }
            resp.sendRedirect(req.getContextPath() + "/");
            return;
        }
        if ((patientPage && !user.isPatient()) || (staffPage && !user.isStaff())
                || (path.equals("/access-codes") && !user.isIssuesCodes())) {
            resp.sendError(HttpServletResponse.SC_FORBIDDEN);
            return;
        }
        chain.doFilter(req, resp);
    }
}
