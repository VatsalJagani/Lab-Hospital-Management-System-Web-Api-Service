package hms.api;

import java.math.BigDecimal;
import java.time.Instant;
import java.time.LocalDate;
import java.util.List;

/** The shapes the API sends back. Field names match its JSON. */
public final class Models {
    private Models() {
    }

    public record Token(String tokenType, String accessToken, long expiresIn) {
    }

    public record Problem(String title, Integer status) {
    }

    public record PatientProfile(int id, String name, String gender, LocalDate birthDate, String city,
            LocalDate registeredOn) {
        public int getId() { return id; }
        public String getName() { return name; }
        public String getGender() { return gender; }
        public LocalDate getBirthDate() { return birthDate; }
        public String getCity() { return city; }
        public LocalDate getRegisteredOn() { return registeredOn; }
    }

    public record VisitSummary(int number, Integer room, Instant admittedAt, Instant dischargedAt, BigDecimal billed,
            int labReports) {
        public int getNumber() { return number; }
        public Integer getRoom() { return room; }
        public Instant getAdmittedAt() { return admittedAt; }
        public Instant getDischargedAt() { return dischargedAt; }
        public BigDecimal getBilled() { return billed; }
        public int getLabReports() { return labReports; }
        public boolean isInHospital() { return dischargedAt == null; }
    }

    public record BillLine(LocalDate date, BigDecimal doctorFee, BigDecimal roomFee, BigDecimal labFee,
            BigDecimal medicineFee, BigDecimal operationFee, BigDecimal otherFee, BigDecimal total) {
        public LocalDate getDate() { return date; }
        public BigDecimal getDoctorFee() { return doctorFee; }
        public BigDecimal getRoomFee() { return roomFee; }
        public BigDecimal getLabFee() { return labFee; }
        public BigDecimal getMedicineFee() { return medicineFee; }
        public BigDecimal getOperationFee() { return operationFee; }
        public BigDecimal getOtherFee() { return otherFee; }
        public BigDecimal getTotal() { return total; }
    }

    public record LabLine(LocalDate date, BigDecimal glucose, BigDecimal hemoglobin, BigDecimal rbc, BigDecimal wbc,
            BigDecimal afp, BigDecimal hcg, BigDecimal psa, String notes, BigDecimal cost) {
        public LocalDate getDate() { return date; }
        public String getNotes() { return notes; }
        public BigDecimal getCost() { return cost; }

        /** Only the tests that were done, in a fixed order, with their units. */
        public List<LabResult> getResults() {
            return java.util.stream.Stream.of(
                    new LabResult("Glucose", glucose, "mg/dL"),
                    new LabResult("Hemoglobin", hemoglobin, "g/dL"),
                    new LabResult("Red cells", rbc, "million/µL"),
                    new LabResult("White cells", wbc, "thousand/µL"),
                    new LabResult("AFP", afp, "ng/mL"),
                    new LabResult("hCG", hcg, "mIU/mL"),
                    new LabResult("PSA", psa, "ng/mL"))
                    .filter(r -> r.value() != null).toList();
        }
    }

    public record LabResult(String name, BigDecimal value, String unit) {
        public String getName() { return name; }
        public BigDecimal getValue() { return value; }
        public String getUnit() { return unit; }
    }

    public record TreatmentLine(LocalDate date, String doctor, String medicines, String labTests, String advice) {
        public LocalDate getDate() { return date; }
        public String getDoctor() { return doctor; }
        public String getMedicines() { return medicines; }
        public String getLabTests() { return labTests; }
        public String getAdvice() { return advice; }
    }

    public record MedicineLine(LocalDate date, String description, BigDecimal cost) {
        public LocalDate getDate() { return date; }
        public String getDescription() { return description; }
        public BigDecimal getCost() { return cost; }
    }

    public record VisitDetail(int number, Integer room, Instant admittedAt, Instant dischargedAt, String admittedBy,
            BigDecimal billed, List<BillLine> bills, List<LabLine> labReports, List<TreatmentLine> treatments,
            List<MedicineLine> medicines) {
        public int getNumber() { return number; }
        public Integer getRoom() { return room; }
        public Instant getAdmittedAt() { return admittedAt; }
        public Instant getDischargedAt() { return dischargedAt; }
        public String getAdmittedBy() { return admittedBy; }
        public BigDecimal getBilled() { return billed; }
        public List<BillLine> getBills() { return bills; }
        public List<LabLine> getLabReports() { return labReports; }
        public List<TreatmentLine> getTreatments() { return treatments; }
        public List<MedicineLine> getMedicines() { return medicines; }
        public boolean isInHospital() { return dischargedAt == null; }
    }

    public record StaffProfile(int id, String name, String role) {
    }

    public record StaffMember(int id, String name, String role) {
        public int getId() { return id; }
        public String getName() { return name; }
        public String getRole() { return role; }
    }

    public record OnShift(int id, String name) {
        public int getId() { return id; }
        public String getName() { return name; }
    }

    public record PlaceSchedule(int id, String kind, String name, OnShift shift1, OnShift shift2, OnShift shift3) {
        public int getId() { return id; }
        public String getKind() { return kind; }
        public String getName() { return name; }
        public List<OnShift> getShifts() { return java.util.Arrays.asList(shift1, shift2, shift3); }
    }

    public record PatientCard(int id, String name, LocalDate registeredOn, boolean hasAccessCode) {
        public int getId() { return id; }
        public String getName() { return name; }
        public LocalDate getRegisteredOn() { return registeredOn; }
        public boolean isHasAccessCode() { return hasAccessCode; }
    }

    public record NewAccessCode(int patientId, String accessCode) {
    }
}
