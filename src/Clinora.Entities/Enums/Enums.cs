namespace Clinora.Entities.Enums;

// All enums are persisted by name; renaming a member requires a data migration.

public enum Gender
{
    Female,
    Male,
}

public enum BloodType
{
    APositive,
    ANegative,
    BPositive,
    BNegative,
    AbPositive,
    AbNegative,
    OPositive,
    ONegative,
}

public enum StaffPosition
{
    Manager,
    Receptionist,
    Nurse,
    Technician,
}

public enum UserRole
{
    Admin,
    Doctor,
    Receptionist,
}

public enum AllergySeverity
{
    Mild,
    Moderate,
    Severe,
}

public enum MedicationForm
{
    Tablet,
    Capsule,
    Injection,
    Inhaler,
    Syrup,
    Mouthwash,
    Spray,
}

public enum DrugClass
{
    Penicillin,
    Cephalosporin,
    Macrolide,
    Fluoroquinolone,
    Nitroimidazole,
    Nsaid,
    Analgesic,
    OpioidAnalgesic,
    NonSelectiveBetaBlocker,
    SelectiveBetaBlocker,
    AceInhibitor,
    AngiotensinReceptorBlocker,
    PotassiumSparingDiuretic,
    Diuretic,
    CalciumChannelBlocker,
    Anticoagulant,
    Antiplatelet,
    Nitrate,
    Pde5Inhibitor,
    SystemicCorticosteroid,
    InhaledCorticosteroid,
    Decongestant,
    Antidiabetic,
    Statin,
    ProtonPumpInhibitor,
    Bronchodilator,
    MuscleRelaxant,
    Antihistamine,
    ThyroidHormone,
    Antidepressant,
    Antiseptic,
    LocalAnesthetic,
    Supplement,
    Triptan,
}

public enum AppointmentStatus
{
    Scheduled,
    Confirmed,
    CheckedIn,
    Completed,
    Cancelled,
    NoShow,
}

public enum AppointmentType
{
    Consultation,
    FollowUp,
    TherapySession,
}

public enum TreatmentStatus
{
    Planned,
    InProgress,
    Suspended,
    Completed,
    Cancelled,
}

public enum SessionStatus
{
    Planned,
    Completed,
    Missed,
    Cancelled,
}

public enum LabOrderStatus
{
    Requested,
    Completed,
    Cancelled,
}

/// <summary>Where a laboratory value stands against its reference limits.</summary>
public enum LabFlag
{
    Low,
    Normal,
    High,
}

public enum ImagingModality
{
    XRay,
    Ultrasound,
    Mri,
    Ct,
}

public enum ImagingSide
{
    None,
    Right,
    Left,
    Both,
}

public enum ImagingStatus
{
    Requested,
    Reported,
    Cancelled,
}

public enum ExaminationSpecialty
{
    General,
    Cardiology,
    Dental,
    Physiotherapy,
    Orthopedics,
}

public enum AiAnalysisType
{
    Anamnesis,
    RiskGuard,
    PostCare,
    Summary,
}

public enum AiProviderKind
{
    Gemini,
    Groq,
    Offline,
}

/// <summary>Ordered from least to most severe; the numeric order is relied upon.</summary>
public enum RiskSeverity
{
    Low,
    Moderate,
    High,
    Critical,
}

public enum RiskCategory
{
    Allergy,
    Contraindication,
    Interaction,
    Duplicate,
}

public enum FindingSource
{
    RuleEngine,
    Ai,
}

public enum TestCategory
{
    Lab,
    Imaging,
    Other,
}

/// <summary>Lifecycle operations of a treatment record; each state says which it allows.</summary>
public enum TreatmentAction
{
    Start,
    Suspend,
    Resume,
    Complete,
    Cancel,
}

/// <summary>What the start of the application is currently waiting for.</summary>
public enum StartupStage
{
    Connecting,
    Migrating,
    Seeding,
}

/// <summary>What the activity log records.</summary>
public enum AuditAction
{
    SignedIn,
    SignInFailed,
    PasswordChanged,
    Viewed,
    Created,
    Updated,
    Deleted,
}
