<%@ tag pageEncoding="UTF-8" body-content="scriptless" %>
<%@ attribute name="title" required="true" %>
<%@ attribute name="active" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="fn" uri="jakarta.tags.functions" %>
<%@ taglib prefix="t" tagdir="/WEB-INF/tags" %>
<c:set var="base" value="${pageContext.request.contextPath}"/>
<c:set var="me" value="${sessionScope.user}"/>
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <meta name="robots" content="noindex">
  <title>${fn:escapeXml(title)} · Hospital Portal</title>
  <link rel="icon" href="${base}/favicon.svg" type="image/svg+xml">
  <link rel="stylesheet" href="${base}/assets/app.css">
  <script src="${base}/assets/app.js" defer></script>
</head>
<body>
<a class="skip" href="#main">Skip to content</a>
<c:if test="${not empty me}">
  <header class="top">
    <div class="top-inner">
      <a class="brand" href="${base}/"><img src="${base}/favicon.svg" alt=""> Hospital Portal</a>
      <nav class="nav" aria-label="Main">
        <c:if test="${me.patient}">
          <a href="${base}/visits" ${active == 'visits' ? 'aria-current="page"' : ''}>My visits</a>
        </c:if>
        <c:if test="${me.staff}">
          <a href="${base}/schedule" ${active == 'schedule' ? 'aria-current="page"' : ''}>Shift schedule</a>
          <c:if test="${me.issuesCodes}">
            <a href="${base}/access-codes" ${active == 'codes' ? 'aria-current="page"' : ''}>Access codes</a>
          </c:if>
        </c:if>
      </nav>
      <div class="who">
        <span><c:out value="${me.name}"/><c:if test="${me.staff}"> <span class="badge"><c:out value="${me.role}"/></span></c:if></span>
        <form method="post" action="${base}/signout">
          <t:csrf/>
          <button class="btn btn-small" type="submit">Sign out</button>
        </form>
      </div>
    </div>
  </header>
</c:if>
<main id="main" class="${empty me ? 'bare' : ''}">
  <c:if test="${not empty sessionScope.flash}">
    <c:set var="flash" value="${sessionScope.flash}"/>
    <div class="note note-${fn:escapeXml(flash.kind)}" role="status">
      <c:out value="${flash.text}"/>
      <c:if test="${not empty flash.secret}">
        <div class="secret"><c:out value="${flash.secret}"/></div>
        <small>Shown once. Only a fingerprint of it is stored, so it can't be looked up again.</small>
      </c:if>
    </div>
    <c:remove var="flash" scope="session"/>
  </c:if>
  <c:if test="${not empty requestScope.error}">
    <div class="note note-error" role="alert"><c:out value="${requestScope.error}"/></div>
  </c:if>
  <jsp:doBody/>
</main>
</body>
</html>
