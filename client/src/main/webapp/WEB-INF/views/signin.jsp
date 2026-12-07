<%@ page contentType="text/html; charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="t" tagdir="/WEB-INF/tags" %>
<c:set var="base" value="${pageContext.request.contextPath}"/>
<t:page title="Sign in">
  <div class="login">
    <div class="login-brand">
      <img src="${base}/favicon.svg" alt="" width="40" height="40">
      <div>
        <h1>Hospital Portal</h1>
        <p class="muted">Your visits, bills and lab reports in one place.</p>
      </div>
    </div>

    <nav class="segmented" aria-label="Who is signing in">
      <a href="${base}/" ${tab == 'patient' ? 'aria-current="page"' : ''}>Patient</a>
      <a href="${base}/?as=staff" ${tab == 'staff' ? 'aria-current="page"' : ''}>Staff</a>
    </nav>

    <div class="card">
      <c:choose>
        <c:when test="${tab == 'staff'}">
          <form class="stack" method="post" action="${base}/signin/staff">
            <t:csrf/>
            <label>User name
              <input name="userName" autocomplete="username" required autofocus value="<c:out value='${userName}'/>">
            </label>
            <label>Password
              <input name="password" type="password" autocomplete="current-password" required>
            </label>
            <button class="btn btn-primary" type="submit">Sign in</button>
          </form>
        </c:when>
        <c:otherwise>
          <form class="stack" method="post" action="${base}/signin/patient">
            <t:csrf/>
            <label>Patient number
              <input name="patientId" inputmode="numeric" pattern="[0-9]*" autocomplete="off" required autofocus
                     value="<c:out value='${patientId}'/>">
            </label>
            <label>Access code <span class="hint">On your admission slip, like ABCD-EFGH</span>
              <input name="accessCode" autocomplete="off" autocapitalize="characters" spellcheck="false" required>
            </label>
            <button class="btn btn-primary" type="submit">See my records</button>
          </form>
          <p class="muted small">Lost your slip? Reception can print a new code.</p>
        </c:otherwise>
      </c:choose>
    </div>
  </div>
</t:page>
