package hms.web;

import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;

/** The sign-in page, or straight on to the right page for someone already signed in. */
@WebServlet(urlPatterns = "")
public final class HomeServlet extends Page {

    @Override
    protected void doGet(HttpServletRequest req, HttpServletResponse resp) throws ServletException, IOException {
        SignedIn user = user(req);
        if (user != null) {
            redirect(req, resp, user.isPatient() ? "/visits" : "/schedule");
            return;
        }
        req.setAttribute("tab", "staff".equals(req.getParameter("as")) ? "staff" : "patient");
        render(req, resp, "signin");
    }
}
