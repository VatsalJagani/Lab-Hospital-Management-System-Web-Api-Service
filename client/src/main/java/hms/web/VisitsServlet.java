package hms.web;

import hms.api.ApiException;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;

/** A patient's own stays (/visits) and one stay in full (/visits/2). */
@WebServlet(urlPatterns = {"/visits", "/visits/*"})
public final class VisitsServlet extends Page {

    @Override
    protected void doGet(HttpServletRequest req, HttpServletResponse resp) throws ServletException, IOException {
        String token = user(req).token();
        String extra = req.getPathInfo();
        try {
            if (extra == null || extra.equals("/")) {
                req.setAttribute("me", api().patientProfile(token));
                req.setAttribute("visits", api().visits(token));
                render(req, resp, "visits");
                return;
            }
            int number = number(extra.substring(1));
            if (number < 1) {
                resp.sendError(HttpServletResponse.SC_NOT_FOUND);
                return;
            }
            req.setAttribute("visit", api().visit(token, number));
            render(req, resp, "visit");
        } catch (ApiException e) {
            apiFailed(req, resp, e);
        }
    }
}
