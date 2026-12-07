<%@ page contentType="text/html; charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="t" tagdir="/WEB-INF/tags" %>
<%@ taglib prefix="hms" uri="/hms" %>
<c:set var="base" value="${pageContext.request.contextPath}"/>
<t:page title="Visit ${visit.number}" active="visits">
  <a class="back no-print" href="${base}/visits">← All visits</a>
  <div class="page-head">
    <div>
      <h1>Visit ${visit.number}</h1>
      <p class="muted">Admitted by <c:out value="${visit.admittedBy}"/></p>
    </div>
    <button class="btn no-print" type="button" data-print>Print</button>
  </div>

  <div class="grid stats">
    <div class="card"><small class="muted">Room</small><div class="stat">${empty visit.room ? '–' : visit.room}</div></div>
    <div class="card"><small class="muted">Admitted</small><div class="stat-sm">${hms:dateTime(visit.admittedAt)}</div></div>
    <div class="card"><small class="muted">Discharged</small>
      <div class="stat-sm">
        <c:choose>
          <c:when test="${visit.inHospital}"><span class="badge badge-live">Still in hospital</span></c:when>
          <c:otherwise>${hms:dateTime(visit.dischargedAt)}</c:otherwise>
        </c:choose>
      </div>
    </div>
    <div class="card"><small class="muted">Billed</small><div class="stat">${hms:money(visit.billed)}</div></div>
  </div>

  <section class="card">
    <h2>Treatment</h2>
    <c:if test="${empty visit.treatments}"><p class="muted">Nothing recorded yet.</p></c:if>
    <c:forEach var="t" items="${visit.treatments}">
      <div class="entry">
        <div class="entry-head"><strong><c:out value="${t.doctor}"/></strong> <span class="muted">${hms:date(t.date)}</span></div>
        <dl class="facts">
          <c:if test="${not empty t.medicines}"><dt>Medicines</dt><dd><c:out value="${t.medicines}"/></dd></c:if>
          <c:if test="${not empty t.labTests}"><dt>Tests</dt><dd><c:out value="${t.labTests}"/></dd></c:if>
          <c:if test="${not empty t.advice}"><dt>Advice</dt><dd><c:out value="${t.advice}"/></dd></c:if>
        </dl>
      </div>
    </c:forEach>
  </section>

  <section class="card">
    <h2>Lab results</h2>
    <c:if test="${empty visit.labReports}"><p class="muted">No lab reports for this visit.</p></c:if>
    <c:forEach var="r" items="${visit.labReports}">
      <div class="entry">
        <div class="entry-head"><strong>${hms:date(r.date)}</strong> <span class="muted">${hms:money(r.cost)}</span></div>
        <div class="results">
          <c:forEach var="x" items="${r.results}">
            <div class="result"><small class="muted"><c:out value="${x.name}"/></small> <span><strong>${hms:number(x.value)}</strong> <small class="muted"><c:out value="${x.unit}"/></small></span></div>
          </c:forEach>
        </div>
        <c:if test="${not empty r.notes}"><p class="lab-note"><c:out value="${r.notes}"/></p></c:if>
      </div>
    </c:forEach>
  </section>

  <section class="card">
    <h2>Medicines</h2>
    <c:choose>
      <c:when test="${empty visit.medicines}"><p class="muted">None charged.</p></c:when>
      <c:otherwise>
        <table class="stack">
          <thead><tr><th>Date</th><th>Medicine</th><th class="num">Cost</th></tr></thead>
          <tbody>
          <c:forEach var="m" items="${visit.medicines}">
            <tr>
              <td data-label="Date">${hms:date(m.date)}</td>
              <td data-label="Medicine"><c:out value="${m.description}"/></td>
              <td data-label="Cost" class="num">${hms:money(m.cost)}</td>
            </tr>
          </c:forEach>
          </tbody>
        </table>
      </c:otherwise>
    </c:choose>
  </section>

  <section class="card">
    <h2>Bill</h2>
    <c:choose>
      <c:when test="${empty visit.bills}"><p class="muted">The bill is made at discharge.</p></c:when>
      <c:otherwise>
        <c:forEach var="b" items="${visit.bills}">
          <table class="bill">
            <caption class="muted">${hms:date(b.date)}</caption>
            <tbody>
              <c:if test="${hms:positive(b.doctorFee)}"><tr><td>Doctor</td><td class="num">${hms:money(b.doctorFee)}</td></tr></c:if>
              <c:if test="${hms:positive(b.roomFee)}"><tr><td>Room</td><td class="num">${hms:money(b.roomFee)}</td></tr></c:if>
              <c:if test="${hms:positive(b.labFee)}"><tr><td>Lab</td><td class="num">${hms:money(b.labFee)}</td></tr></c:if>
              <c:if test="${hms:positive(b.medicineFee)}"><tr><td>Medicines</td><td class="num">${hms:money(b.medicineFee)}</td></tr></c:if>
              <c:if test="${hms:positive(b.operationFee)}"><tr><td>Operation</td><td class="num">${hms:money(b.operationFee)}</td></tr></c:if>
              <c:if test="${hms:positive(b.otherFee)}"><tr><td>Other</td><td class="num">${hms:money(b.otherFee)}</td></tr></c:if>
              <tr class="total"><td>Total</td><td class="num">${hms:money(b.total)}</td></tr>
            </tbody>
          </table>
        </c:forEach>
      </c:otherwise>
    </c:choose>
  </section>
</t:page>
