using Microsoft.AspNetCore.Identity;

namespace Hms.Api.Data;

/// <summary>
/// Made-up people and stays, so the API and the web client can be tried straight away.
/// Only loaded when Hms:SeedDemoData is true and the database is empty.
/// </summary>
public static class DemoData
{
    public const string StaffPassword = "demo-hms-2027";
    public const int PatientAsha = 1001;
    public const int PatientRavi = 1002;
    public const string AshaCode = "DEMO-2027";
    public const string RaviCode = "DEMO-2028";

    public static void Seed(HmsDb db, IPasswordHasher<Employee> staffHasher, IPasswordHasher<Patient> patientHasher, DateOnly today)
    {
        if (db.Employees.Any()) return;

        Employee Staff(int id, string name, StaffRole role, string user)
        {
            var e = new Employee { Id = id, Name = name, Role = role, UserName = user };
            e.PasswordHash = staffHasher.HashPassword(e, StaffPassword);
            return e;
        }

        var admin = Staff(1, "Neha Desai", StaffRole.Admin, "admin");
        var drMehta = Staff(2, "Dr. Arjun Mehta", StaffRole.Doctor, "drmehta");
        var drIyer = Staff(3, "Dr. Kavya Iyer", StaffRole.Doctor, "driyer");
        var nursePatel = Staff(4, "Meera Patel", StaffRole.Nurse, "mpatel");
        var nurseKhan = Staff(5, "Imran Khan", StaffRole.Nurse, "ikhan");
        var reception = Staff(6, "Rohan Joshi", StaffRole.Reception, "rjoshi");
        var lab = Staff(7, "Sana Qureshi", StaffRole.Lab, "squreshi");
        db.Employees.AddRange(admin, drMehta, drIyer, nursePatel, nurseKhan, reception, lab);

        db.Places.AddRange(
            new Place { Id = 1, Kind = "Ward", Name = "General ward A", Shift1Id = 4, Shift2Id = 5, Shift3Id = 4 },
            new Place { Id = 2, Kind = "ICU", Name = "ICU", Shift1Id = 2, Shift2Id = 3 },
            new Place { Id = 3, Kind = "Theatre", Name = "Operation theatre 1", Shift1Id = 3 },
            new Place { Id = 4, Kind = "Front desk", Name = "Reception", Shift1Id = 6, Shift2Id = 6 });

        var asha = new Patient
        {
            Id = PatientAsha, Name = "Asha Verma", Gender = "F", City = "Ahmedabad", Phone = "+91 90000 00001",
            BirthDate = new DateOnly(1988, 4, 12), RegisteredOn = today.AddDays(-400),
        };
        asha.AccessCodeHash = patientHasher.HashPassword(asha, AshaCode);
        var ravi = new Patient
        {
            Id = PatientRavi, Name = "Ravi Shah", Gender = "M", City = "Surat",
            BirthDate = new DateOnly(1961, 11, 3), RegisteredOn = today.AddDays(-30),
        };
        ravi.AccessCodeHash = patientHasher.HashPassword(ravi, RaviCode);
        db.Patients.AddRange(asha, ravi);

        DateTime At(int daysAgo, int hour) => today.AddDays(-daysAgo).ToDateTime(new TimeOnly(hour, 0), DateTimeKind.Utc);
        DateOnly Day(int daysAgo) => today.AddDays(-daysAgo);

        db.Visits.AddRange(
            new Visit
            {
                PatientId = PatientAsha, Number = 1, Room = 204, AdmittedAt = At(380, 9), DischargedAt = At(377, 11), AdmittedById = 6,
                Bills = [new Bill { Date = Day(377), DoctorFee = 1500, RoomFee = 4500, LabFee = 900, MedicineFee = 640, OtherFee = 200 }],
                LabReports = [new LabReport { Date = Day(379), Glucose = 92, Hemoglobin = 12.8m, Rbc = 4.5m, Wbc = 11.2m, Cost = 900, Notes = "White cells a little high." }],
                Treatments = [new Treatment { Date = Day(380), DoctorId = 2, Medicines = "Amoxicillin 500 mg, three times a day for 5 days", LabTests = "Blood count, glucose", Advice = "Rest and plenty of fluids." }],
                Medicines = [new MedicineCharge { Date = Day(380), Description = "Amoxicillin 500 mg x 15", Cost = 240 }, new MedicineCharge { Date = Day(378), Description = "Paracetamol 650 mg x 10", Cost = 40 }],
            },
            new Visit
            {
                PatientId = PatientAsha, Number = 2, Room = 112, AdmittedAt = At(3, 14), AdmittedById = 6,
                LabReports = [new LabReport { Date = Day(2), Glucose = 88, Hemoglobin = 13.1m, Rbc = 4.6m, Wbc = 7.4m, Cost = 900 }],
                Treatments = [new Treatment { Date = Day(3), DoctorId = 3, LabTests = "Blood count", Advice = "Observation overnight." }],
            },
            new Visit
            {
                PatientId = PatientRavi, Number = 1, Room = 301, AdmittedAt = At(28, 8), DischargedAt = At(21, 10), AdmittedById = 6,
                Bills = [new Bill { Date = Day(21), DoctorFee = 6000, RoomFee = 21000, LabFee = 2400, MedicineFee = 3100, OperationFee = 45000 }],
                LabReports = [new LabReport { Date = Day(27), Glucose = 131, Hemoglobin = 11.9m, Psa = 2.1m, Cost = 2400, Notes = "Fasting glucose above range." }],
                Treatments = [new Treatment { Date = Day(27), DoctorId = 3, Medicines = "Metformin 500 mg twice a day", LabTests = "Glucose, PSA", Advice = "Low sugar diet; review in 3 months." }],
                Medicines = [new MedicineCharge { Date = Day(27), Description = "Metformin 500 mg x 60", Cost = 180 }],
            });

        db.SaveChanges();
    }
}
