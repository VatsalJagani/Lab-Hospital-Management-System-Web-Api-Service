package hms.web;

import java.io.Serializable;
import java.time.Instant;

/** Who is signed in to this browser session, and the API token used on their behalf. */
public record SignedIn(Kind kind, int id, String name, String role, String token, Instant expires)
        implements Serializable {
    public static final String ATTRIBUTE = "user";

    public enum Kind { PATIENT, STAFF }

    public boolean isPatient() { return kind == Kind.PATIENT; }
    public boolean isStaff() { return kind == Kind.STAFF; }
    public boolean isAdmin() { return isStaff() && "Admin".equals(role); }
    /** Admin and reception hand out patient access codes. */
    public boolean isIssuesCodes() { return isStaff() && ("Admin".equals(role) || "Reception".equals(role)); }
    public String getName() { return name; }
    public String getRole() { return role; }
    public int getId() { return id; }

    /** Token is deliberately not a bean property, so no page can print it by mistake. */
    @Override
    public String toString() {
        return "SignedIn[" + kind + " " + id + "]";
    }
}
