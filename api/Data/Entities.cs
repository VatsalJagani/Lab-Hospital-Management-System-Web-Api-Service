namespace Hms.Api.Data;

public enum StaffRole
{
    Admin,
    Doctor,
    Nurse,
    Reception,
    Lab,
}

public sealed class Employee
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public StaffRole Role { get; set; }
    public required string UserName { get; set; }
    public string PasswordHash { get; set; } = "";
    public string? Phone { get; set; }
    public bool Active { get; set; } = true;
}

public sealed class Patient
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Phone { get; set; }
    public string? City { get; set; }
    public DateOnly? BirthDate { get; set; }
    /// <summary>"F", "M" or "X".</summary>
    public required string Gender { get; set; }
    public DateOnly RegisteredOn { get; set; }
    /// <summary>Hash of the code printed on the patient's admission slip. Never the code itself.</summary>
    public string AccessCodeHash { get; set; } = "";
    public List<Visit> Visits { get; set; } = [];
}

/// <summary>One stay in hospital (a "check-in" in the first version).</summary>
public sealed class Visit
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }
    /// <summary>1 for the patient's first visit, 2 for the second, and so on.</summary>
    public int Number { get; set; }
    public int? Room { get; set; }
    public DateTime AdmittedAt { get; set; }
    public DateTime? DischargedAt { get; set; }
    public int AdmittedById { get; set; }
    public Employee? AdmittedBy { get; set; }
    public List<Bill> Bills { get; set; } = [];
    public List<LabReport> LabReports { get; set; } = [];
    public List<Treatment> Treatments { get; set; } = [];
    public List<MedicineCharge> Medicines { get; set; } = [];
}

public sealed class Bill
{
    public int Id { get; set; }
    public int VisitId { get; set; }
    public DateOnly Date { get; set; }
    public decimal DoctorFee { get; set; }
    public decimal RoomFee { get; set; }
    public decimal LabFee { get; set; }
    public decimal MedicineFee { get; set; }
    public decimal OperationFee { get; set; }
    public decimal OtherFee { get; set; }

    public decimal Total => DoctorFee + RoomFee + LabFee + MedicineFee + OperationFee + OtherFee;
}

public sealed class LabReport
{
    public int Id { get; set; }
    public int VisitId { get; set; }
    public DateOnly Date { get; set; }
    public decimal? Glucose { get; set; }
    public decimal? Hemoglobin { get; set; }
    public decimal? Rbc { get; set; }
    public decimal? Wbc { get; set; }
    public decimal? Afp { get; set; }
    public decimal? Hcg { get; set; }
    public decimal? Psa { get; set; }
    public string? Notes { get; set; }
    public decimal Cost { get; set; }
}

public sealed class Treatment
{
    public int Id { get; set; }
    public int VisitId { get; set; }
    public DateOnly Date { get; set; }
    public int DoctorId { get; set; }
    public Employee? Doctor { get; set; }
    public string? Medicines { get; set; }
    public string? LabTests { get; set; }
    public string? Advice { get; set; }
}

public sealed class MedicineCharge
{
    public int Id { get; set; }
    public int VisitId { get; set; }
    public DateOnly Date { get; set; }
    public required string Description { get; set; }
    public decimal Cost { get; set; }
}

/// <summary>A ward, ICU or theatre that needs someone on each of three shifts.</summary>
public sealed class Place
{
    public int Id { get; set; }
    public required string Kind { get; set; }
    public required string Name { get; set; }
    public int? Shift1Id { get; set; }
    public int? Shift2Id { get; set; }
    public int? Shift3Id { get; set; }
}
