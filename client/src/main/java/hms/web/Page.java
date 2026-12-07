package hms.web;

import hms.api.ApiClient;
import hms.api.ApiException;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;

/** Shared helpers for the servlets. */
public abstract class Page extends HttpServlet {

    protected ApiClient api() {
        return App.from(getServletContext()).api();
    }

    protected static SignedIn user(HttpServletRequest req) {
        HttpSession session = req.getSession(false);
        return session == null ? null : (SignedIn) session.getAttribute(SignedIn.ATTRIBUTE);
    }

    protected static void render(HttpServletRequest req, HttpServletResponse resp, String view)
            throws ServletException, IOException {
        req.getRequestDispatcher("/WEB-INF/views/" + view + ".jsp").forward(req, resp);
    }

    protected static void redirect(HttpServletRequest req, HttpServletResponse resp, String path) throws IOException {
        resp.sendRedirect(req.getContextPath() + path);
    }

    protected static void flash(HttpServletRequest req, String kind, String text) {
        req.getSession().setAttribute(Flash.ATTRIBUTE, new Flash(kind, text, null));
    }

    /** Ends the session and starts a fresh one carrying only the message. */
    static void signOut(HttpServletRequest req, Flash message) {
        HttpSession old = req.getSession(false);
        if (old != null) {
            old.invalidate();
        }
        HttpSession fresh = req.getSession(true);
        Csrf.token(fresh);
        if (message != null) {
            fresh.setAttribute(Flash.ATTRIBUTE, message);
        }
    }

    /** What to show when the API says no. */
    protected static void apiFailed(HttpServletRequest req, HttpServletResponse resp, ApiException e)
            throws ServletException, IOException {
        switch (e.status()) {
            case 401 -> {
                signOut(req, new Flash("info", "Your sign-in has ended. Please sign in again.", null));
                redirect(req, resp, "/");
            }
            case 403 -> resp.sendError(HttpServletResponse.SC_FORBIDDEN);
            case 404 -> resp.sendError(HttpServletResponse.SC_NOT_FOUND);
            default -> {
                resp.setStatus(e.unreachable() ? HttpServletResponse.SC_SERVICE_UNAVAILABLE : HttpServletResponse.SC_BAD_GATEWAY);
                req.setAttribute("problem", e.getMessage());
                render(req, resp, "error");
            }
        }
    }

    /** A whole positive number from a form or the address, or -1. */
    protected static int number(String value) {
        if (value == null || !value.trim().matches("\\d{1,9}")) {
            return -1;
        }
        return Integer.parseInt(value.trim());
    }
}
