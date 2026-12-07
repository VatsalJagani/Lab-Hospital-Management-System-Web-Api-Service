<%@ page contentType="text/html; charset=UTF-8" isErrorPage="true" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="t" tagdir="/WEB-INF/tags" %>
<c:set var="base" value="${pageContext.request.contextPath}"/>
<c:set var="code" value="${pageContext.response.status}"/>
<t:page title="Something went wrong">
  <div class="card empty">
    <c:choose>
      <c:when test="${not empty problem}"><h1>We couldn't load this</h1><p><c:out value="${problem}"/></p></c:when>
      <c:when test="${code == 403 and not empty requestScope['jakarta.servlet.error.message']}"><h1>Not allowed</h1><p><c:out value="${requestScope['jakarta.servlet.error.message']}"/></p></c:when>
      <c:when test="${code == 403}"><h1>Not allowed</h1><p>Your account can't open this page.</p></c:when>
      <c:when test="${code == 404}"><h1>Not found</h1><p>There's nothing at this address.</p></c:when>
      <c:when test="${code == 405}"><h1>Not here</h1><p>This page can't be used that way.</p></c:when>
      <c:otherwise><h1>Something went wrong</h1><p>Please try again. If it keeps happening, tell the IT desk.</p></c:otherwise>
    </c:choose>
    <a class="btn" href="${base}/">Go to the start</a>
  </div>
</t:page>
