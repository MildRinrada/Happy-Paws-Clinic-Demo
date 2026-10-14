namespace HappyPaws.Domain.Auditing;

/// <summary>
/// The explicit list of actions this platform audits.
/// <para>
/// <b>This list is the answer to a gap in the API contract.</b> The reference gives two endpoints
/// that read audit logs — <c>GET /staff/audit-logs</c> and <c>GET /staff/audit-logs/access</c> —
/// but never states which actions must be written. Without a named list, "audited" degrades into
/// whatever each module happened to remember, which is indistinguishable from not being audited at
/// all. So the list lives here, in one file, and is part of the contract this codebase keeps. See
/// <c>docs/contract-extensions.md § 5</c>.
/// </para>
/// <para>
/// Two rules govern additions. An action belongs here if it <b>touches personal or health data</b>,
/// or if it <b>changes who can do what</b>. An action does not belong here merely because it was
/// interesting to a developer — the log is read during an incident, and volume is what makes a log
/// unreadable.
/// </para>
/// <para>
/// <b>One omission is deliberate</b>, and it is here so it reads as a decision rather than an
/// oversight. Searching or opening a <i>customer</i> record writes nothing — a receptionist looks up dozens of people an hour, and logging that would drown
/// <c>record.viewed</c>, which is the row the access log exists for. The line is drawn at health
/// data: reading a patient's file or timeline is audited, reading a phone number is not.
/// </para>
/// </summary>
public static class AuditActions
{
    // ---- Access to health data (the "access log" the contract reads separately) --------------

    /// <summary>A signed medical record was opened. The single most important row in this table.</summary>
    public const string RecordViewed = "record.viewed";

    // ---- Changes to health data ---------------------------------------------------------------

    public const string RecordAmended = "record.amended";

    public const string AllergyRecorded = "pet.allergy_recorded";
    public const string PetMarkedDeceased = "pet.marked_deceased";
    public const string PetCreated = "pet.created";

    /// <summary>
    /// Staff corrected a patient's identity card. Carries each changed field before and after.
    /// Not in the API reference; see <c>docs/contract-extensions.md § 28</c>.
    /// </summary>
    public const string PetUpdated = "pet.updated";

    /// <summary>
    /// A death recorded by mistake was taken back, with the reason. Not in the API reference; see
    /// <c>docs/contract-extensions.md § 29</c>.
    /// </summary>
    public const string PetDeceasedUndone = "pet.deceased_undone";

    // ---- Personal data and consent ------------------------------------------------------------

    /// <summary>A person's record was created. Who entered it is the first question of any dispute.</summary>
    public const string CustomerCreated = "customer.created";

    // ---- Actions that change who can do what --------------------------------------------------

    /// <summary>A customer opened an online account with a phone number they proved with a code.</summary>
    public const string AccountRegistered = "auth.registered";

    /// <summary>A password was set from a reset link rather than by someone who knew the old one.</summary>
    public const string PasswordReset = "auth.password_reset";
    public const string PetAccessGranted = "pet.access_granted";
    public const string PetAccessRevoked = "pet.access_revoked";

    /// <summary>
    /// The first owner account was created from the server's own command line. The one entry with
    /// no actor: nobody could be signed in yet, which is exactly why it has to be on record.
    /// </summary>
    public const string ClinicBootstrapped = "clinic.bootstrapped";

    /// <summary>An operator re-issued an account's password and second factor from the command line.</summary>
    public const string CredentialsReset = "auth.credentials_reset";

    /// <summary>
    /// What the public website says about a member changed, including whether it lists them at all.
    /// Audited because it publishes a person's name and face.
    /// </summary>
    public const string StaffPublicProfileUpdated = "staff.public_profile_updated";

    /// <summary>The operator's <c>seed-staff</c> command created sample staff accounts. Written without an actor.</summary>
    public const string StaffSeeded = "staff.seeded";

    /// <summary>Someone changed their own name, email, phone, language or notification choices.</summary>
    public const string AccountProfileUpdated = "account.profile_updated";

    /// <summary>An account set up or replaced its own second factor.</summary>
    public const string TwoFactorEnrolled = "auth.two_factor_enrolled";

    /// <summary>
    /// A sign-in used a recovery code instead of the authenticator app. Rare by design, so worth
    /// noticing: it is also what someone holding a stolen code would do.
    /// </summary>
    public const string RecoveryCodeUsed = "auth.recovery_code_used";

    // ---- The roster: who is in, when ------------------------------------------------------------

    /// <summary>Shifts were added to the roster. Changes what can be booked.</summary>
    public const string ShiftsCreated = "schedule.shifts_created";

    public const string RoleCreated = "role.created";

    /// <summary>
    /// A role's scope set was replaced. Everyone holding the role changed what they can do in one
    /// request, so the before and after are both in the details.
    /// </summary>
    public const string RolePermissionsReplaced = "role.permissions_replaced";

    /// <summary>
    /// A branch's name, address, pin or exam rooms changed (<c>docs/contract-extensions.md § 51</c>).
    /// Audited because the rooms are what the queue sends people to, and the address is where the
    /// website sends them; the details carry each changed part before and after.
    /// </summary>
    public const string BranchUpdated = "branch.updated";

    // ---- Clinic operations with a duty-of-care consequence -------------------------------------

    public const string AppointmentCancelled = "appointment.cancelled";

    public const string QueuePriorityChanged = "queue.priority_changed";

    /// <summary>
    /// A waiting-room screen was made and its setup code shown (<c>docs/contract-extensions.md § 30</c>):
    /// a credential that opens a branch's queue without a person signed in.
    /// </summary>
    public const string QueueDisplayCreated = "queue.display_created";

    /// <summary>The TV traded its setup code for its token. Nobody is signed in, so the row has no actor.</summary>
    public const string QueueDisplayClaimed = "queue.display_claimed";

    /// <summary>A screen's token was stopped. Its next request is refused.</summary>
    public const string QueueDisplayRevoked = "queue.display_revoked";

    /// <summary>A service's price list was set or scheduled. Who changed what a visit costs, and from when.</summary>
    public const string ServicePricingChanged = "service.pricing_changed";

    /// <summary>
    /// The subset read by <c>GET /staff/audit-logs/access</c> — "การเปิดดูเวชระเบียนของคนไข้แต่ละราย".
    /// <para>
    /// Reads are separated from writes because they answer a different question. "Who changed this
    /// record" is a clinical-governance question; "who looked at this patient's file" is a privacy
    /// question, and it is the one a data subject is entitled to ask.
    /// </para>
    /// </summary>
    public static readonly IReadOnlyList<string> AccessActions =
    [
        RecordViewed,
    ];

    /// <summary>Every action this platform is expected to write. Asserted against in a unit test.</summary>
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        RecordViewed, RecordAmended, AllergyRecorded, PetMarkedDeceased, PetCreated,
        PetUpdated, PetDeceasedUndone, CustomerCreated, AccountRegistered, PasswordReset,
        PetAccessGranted, PetAccessRevoked, ClinicBootstrapped, CredentialsReset, StaffPublicProfileUpdated,
        StaffSeeded, AccountProfileUpdated, TwoFactorEnrolled, RecoveryCodeUsed, ShiftsCreated,
        RoleCreated, RolePermissionsReplaced, BranchUpdated, AppointmentCancelled, QueuePriorityChanged,
        QueueDisplayCreated, QueueDisplayClaimed, QueueDisplayRevoked, ServicePricingChanged,
    };

    public static bool IsKnown(string action) => All.Contains(action);

    public static bool IsAccess(string action) => AccessActions.Contains(action);
}

/// <summary>The kinds of thing an audit row can point at. Kept short on purpose.</summary>
public static class AuditResources
{
    public const string MedicalRecord = "medical_record";
    public const string Consultation = "consultation";
    public const string Pet = "pet";
    public const string Customer = "customer";
    public const string Appointment = "appointment";
    public const string QueueTicket = "queue_ticket";
    public const string QueueDisplay = "queue_display";
    public const string UserAccount = "user_account";
    public const string StaffMember = "staff_member";
    public const string Role = "role";
    public const string Service = "service";

    /// <summary>A site of the clinic (<c>docs/contract-extensions.md § 51</c>).</summary>
    public const string Branch = "branch";

}
