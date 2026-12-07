package hms.web;

import hms.api.ApiClient;
import jakarta.servlet.ServletContext;
import jakarta.servlet.ServletContextEvent;
import jakarta.servlet.ServletContextListener;
import jakarta.servlet.annotation.WebListener;
import java.time.DateTimeException;
import java.time.ZoneId;

/**
 * Settings, read once at start-up from environment variables (or Java system properties of the
 * same name):
 * <ul>
 * <li>HMS_API_URL: where the API runs, such as https://hms-api.example.org (default http://localhost:5027)</li>
 * <li>HMS_TIME_ZONE: the hospital's time zone for showing admission times (default Asia/Kolkata)</li>
 * </ul>
 */
@WebListener
public final class App implements ServletContextListener {
    private static final String ATTRIBUTE = App.class.getName();

    private ApiClient api;
    private ZoneId zone;

    public static App from(ServletContext context) {
        return (App) context.getAttribute(ATTRIBUTE);
    }

    public ApiClient api() {
        return api;
    }

    public ZoneId zone() {
        return zone;
    }

    @Override
    public void contextInitialized(ServletContextEvent event) {
        api = new ApiClient(setting("HMS_API_URL", "http://localhost:5027"));
        try {
            zone = ZoneId.of(setting("HMS_TIME_ZONE", "Asia/Kolkata"));
        } catch (DateTimeException e) {
            throw new IllegalStateException("HMS_TIME_ZONE is not a time zone name, such as Asia/Kolkata", e);
        }
        Format.zone(zone);
        event.getServletContext().setAttribute(ATTRIBUTE, this);
        event.getServletContext().log("Hospital Management System client using the API at " + api.base());
    }

    private static String setting(String name, String fallback) {
        String value = System.getProperty(name);
        if (value == null || value.isBlank()) {
            value = System.getenv(name);
        }
        return value == null || value.isBlank() ? fallback : value.trim();
    }
}
