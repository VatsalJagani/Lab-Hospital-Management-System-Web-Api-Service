package hms.web;

import hms.api.ApiException;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;

/** Who is on each shift. Admins can change it; everyone else on staff can read it. */
@WebServlet(urlPatterns = "/schedule")
public final class ScheduleServlet extends Page {

    @Override
    protected void doGet(HttpServletRequest req, HttpServletResponse resp) throws ServletException, IOException {
        SignedIn user = user(req);
        try {
            req.setAttribute("places", api().places(user.token()));
            if (user.isAdmin()) {
                req.setAttribute("staff", api().employees(user.token()));
            }
            render(req, resp, "schedule");
        } catch (ApiException e) {
            apiFailed(req, resp, e);
        }
    }

    @Override
    protected void doPost(HttpServletRequest req, HttpServletResponse resp) throws ServletException, IOException {
        SignedIn user = user(req);
        if (!user.isAdmin()) {
            resp.sendError(HttpServletResponse.SC_FORBIDDEN);
            return;
        }
        int place = number(req.getParameter("place"));
        int shift = number(req.getParameter("shift"));
        String who = req.getParameter("employee");
        Integer employee = who == null || who.isEmpty() ? null : number(who);
        if (place < 1 || shift < 1 || shift > 3 || (employee != null && employee < 1)) {
            flash(req, "error", "That shift change didn't make sense. Please pick again.");
            redirect(req, resp, "/schedule");
            return;
        }
        try {
            api().setShift(user.token(), place, shift, employee);
            flash(req, "ok", employee == null ? "Shift cleared." : "Shift updated.");
        } catch (ApiException e) {
            if (e.status() == 401 || e.status() == 403) {
                apiFailed(req, resp, e);
                return;
            }
            flash(req, "error", e.getMessage());
        }
        redirect(req, resp, "/schedule");
    }
}
