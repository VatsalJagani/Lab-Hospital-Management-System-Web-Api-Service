package hms.web;

import java.io.Serializable;

/** A one-time message shown on the next page, after a redirect. */
public record Flash(String kind, String text, String secret) implements Serializable {
    public static final String ATTRIBUTE = "flash";

    public String getKind() { return kind; }
    public String getText() { return text; }
    public String getSecret() { return secret; }
}
