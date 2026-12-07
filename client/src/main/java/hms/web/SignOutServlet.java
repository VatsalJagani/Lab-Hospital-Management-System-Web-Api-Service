package hms.web;

import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;

@WebServlet(urlPatterns = "/signout")
public final class SignOutServlet extends Page {

    @Override
    protected void doPost(HttpServletRequest req, HttpServletResponse resp) throws IOException {
        signOut(req, new Flash("ok", "You're signed out.", null));
        redirect(req, resp, "/");
    }
}
