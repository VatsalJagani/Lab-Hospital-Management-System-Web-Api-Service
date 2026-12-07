<%@ page contentType="text/html; charset=UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="t" tagdir="/WEB-INF/tags" %>
<c:set var="base" value="${pageContext.request.contextPath}"/>
<c:set var="me" value="${sessionScope.user}"/>
<t:page title="Shift schedule" active="schedule">
  <div class="page-head">
    <div>
      <h1>Shift schedule</h1>
      <p class="muted">Who is on each shift today.<c:if test="${me.admin}"> Pick a name to change it.</c:if></p>
    </div>
  </div>

  <div class="card">
    <table class="stack schedule">
      <thead><tr><th>Place</th><th>Shift 1</th><th>Shift 2</th><th>Shift 3</th></tr></thead>
      <tbody>
      <c:forEach var="p" items="${places}">
        <tr>
          <td data-label="Place"><strong><c:out value="${p.name}"/></strong><br><small class="muted"><c:out value="${p.kind}"/></small></td>
          <c:forEach var="s" items="${p.shifts}" varStatus="i">
            <td data-label="Shift ${i.count}">
              <c:choose>
                <c:when test="${me.admin}">
                  <form class="shift-form" method="post" action="${base}/schedule">
                    <t:csrf/>
                    <input type="hidden" name="place" value="${p.id}">
                    <input type="hidden" name="shift" value="${i.count}">
                    <select name="employee" aria-label="Shift ${i.count} at ${p.name}" data-autosubmit>
                      <option value="">Nobody</option>
                      <c:forEach var="e" items="${staff}">
                        <option value="${e.id}" ${not empty s and s.id == e.id ? 'selected' : ''}><c:out value="${e.name}"/> (<c:out value="${e.role}"/>)</option>
                      </c:forEach>
                    </select>
                    <button class="btn btn-small" type="submit" data-autosubmit-button>Save</button>
                  </form>
                </c:when>
                <c:when test="${empty s}"><span class="badge badge-warn">Nobody</span></c:when>
                <c:otherwise><c:out value="${s.name}"/></c:otherwise>
              </c:choose>
            </td>
          </c:forEach>
        </tr>
      </c:forEach>
      </tbody>
    </table>
  </div>
</t:page>
