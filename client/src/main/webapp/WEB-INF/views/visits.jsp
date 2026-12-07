<%@ page contentType="text/html; charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="t" tagdir="/WEB-INF/tags" %>
<%@ taglib prefix="hms" uri="/hms" %>
<c:set var="base" value="${pageContext.request.contextPath}"/>
<t:page title="My visits" active="visits">
  <div class="page-head">
    <div>
      <h1>Hello, <c:out value="${me.name}"/></h1>
      <p class="muted">Patient ${me.id} · with us since ${hms:date(me.registeredOn)}</p>
    </div>
  </div>

  <c:choose>
    <c:when test="${empty visits}">
      <div class="card empty">No visits yet.</div>
    </c:when>
    <c:otherwise>
      <ul class="visit-list">
        <c:forEach var="v" items="${visits}">
          <li>
            <a class="card tile visit" href="${base}/visits/${v.number}">
              <div>
                <div class="visit-title">
                  Visit ${v.number}
                  <c:choose>
                    <c:when test="${v.inHospital}"><span class="badge badge-live">In hospital</span></c:when>
                    <c:otherwise><span class="badge badge-done">Discharged</span></c:otherwise>
                  </c:choose>
                </div>
                <div class="muted">
                  ${hms:dateTime(v.admittedAt)}<c:if test="${not empty v.room}"> · Room ${v.room}</c:if>
                </div>
              </div>
              <div class="visit-money">
                <c:choose>
                  <c:when test="${hms:positive(v.billed)}"><strong>${hms:money(v.billed)}</strong><small>billed</small></c:when>
                  <c:otherwise><small class="muted">Not billed yet</small></c:otherwise>
                </c:choose>
              </div>
            </a>
          </li>
        </c:forEach>
      </ul>
    </c:otherwise>
  </c:choose>
</t:page>
