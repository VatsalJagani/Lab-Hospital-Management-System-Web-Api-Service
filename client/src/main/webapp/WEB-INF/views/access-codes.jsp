<%@ page contentType="text/html; charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="t" tagdir="/WEB-INF/tags" %>
<%@ taglib prefix="hms" uri="/hms" %>
<c:set var="base" value="${pageContext.request.contextPath}"/>
<t:page title="Access codes" active="codes">
  <div class="page-head">
    <div>
      <h1>Patient access codes</h1>
      <p class="muted">Patients sign in with their number and the code on their admission slip.</p>
    </div>
  </div>

  <div class="card">
    <form class="actions-bar" method="get" action="${base}/access-codes">
      <label class="inline">Patient number
        <input name="patient" inputmode="numeric" required value="<c:out value='${query}'/>">
      </label>
      <button class="btn" type="submit">Look up</button>
    </form>
  </div>

  <c:if test="${not empty patient}">
    <div class="card">
      <h2><c:out value="${patient.name}"/></h2>
      <p class="muted">Patient ${patient.id} · registered ${hms:date(patient.registeredOn)} ·
        ${patient.hasAccessCode ? 'has a code' : 'no code yet'}</p>
      <form method="post" action="${base}/access-codes"
            data-confirm="${patient.hasAccessCode ? 'Their current code will stop working. Issue a new one?' : ''}">
        <t:csrf/>
        <input type="hidden" name="patient" value="${patient.id}">
        <button class="btn btn-primary" type="submit">${patient.hasAccessCode ? 'Issue a new code' : 'Issue a code'}</button>
      </form>
    </div>
  </c:if>
</t:page>
