package hms.web;

import hms.api.ApiException;
import hms.api.Models.NewAccessCode;
import hms.api.Models.PatientCard;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;

/**
 * Reception and admins look up a patient by number, check the name, and print a new access code
 * on the admission slip. The code is shown once and replaces any earlier code.
 */
@WebServlet(urlPatterns = "/access-codes")
public final class AccessCodeServlet extends Page {

    @Override
    protected void doGet(HttpServletRequest req, HttpServletResponse resp) throws ServletException, IOException {
        String raw = req.getParameter("patient");
        if (raw != null && !raw.isBlank()) {
            req.setAttribute("query", raw);
            int id = number(raw);
            if (id < 1) {
                req.setAttribute("error", "A patient number is digits only.");
            } else {
                try {
                    req.setAttribute("patient", api().patient(user(req).token(), id));
                } catch (ApiException e) {
                    if (e.status() != 404) {
                        apiFailed(req, resp, e);
                        return;
                    }
                    req.setAttribute("error", "No patient has number " + id + ".");
                }
            }
        }
        render(req, resp, "access-codes");
    }

    @Override
    protected void doPost(HttpServletRequest req, HttpServletResponse resp) throws ServletException, IOException {
        int id = number(req.getParameter("patient"));
        if (id < 1) {
            redirect(req, resp, "/access-codes");
            return;
        }
        try {
            PatientCard patient = api().patient(user(req).token(), id);
            NewAccessCode code = api().issueAccessCode(user(req).token(), id);
            req.getSession().setAttribute(Flash.ATTRIBUTE, new Flash("secret",
                    "New access code for " + patient.name() + " (patient " + id + "). Print it on their slip now; "
                            + "any earlier code has stopped working.", code.accessCode()));
            redirect(req, resp, "/access-codes");
        } catch (ApiException e) {
            apiFailed(req, resp, e);
        }
    }
}
