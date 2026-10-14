namespace HappyPaws.Domain.Access;

/// <summary>
/// The catalogue of <c>resource:action</c> scopes defined by the API contract.
/// <para>
/// This is the authoritative list served by <c>GET /staff/permissions</c> and validated against by
/// <c>PUT /staff/roles/{id}/permissions</c> ("ตรวจ scope ที่ไม่มีจริง" — reject unknown scopes).
/// Every scope here is taken from the API contract; do not invent new ones without a corresponding
/// change to the contract.
/// </para>
/// </summary>
public static class Scopes
{
    /// <summary>Wildcard granted to <c>clinic_owner</c>. Also used as the suffix in <c>consult:*</c>.</summary>
    public const string Wildcard = "*";

    public static class Settings
    {
        public const string Read = "settings:read";
        public const string Write = "settings:write";

        /// <summary>Withheld from <c>clinic_admin</c>; owner only.</summary>
        public const string Danger = "settings:danger";
    }

    public static class Staff
    {
        public const string Read = "staff:read";
        public const string Manage = "staff:manage";
    }

    public static class Role
    {
        public const string Read = "role:read";
        public const string Manage = "role:manage";
    }

    public static class Customer
    {
        public const string Read = "customer:read";
        public const string Write = "customer:write";
        public const string Merge = "customer:merge";
    }

    public static class Patient
    {
        public const string Read = "patient:read";
        public const string Write = "patient:write";
    }

    public static class Record
    {
        public const string Read = "record:read";
        public const string Write = "record:write";
        public const string Sign = "record:sign";
    }

    public static class Service
    {
        public const string Manage = "service:manage";
    }

    public static class Appointment
    {
        public const string Read = "appointment:read";
        public const string Write = "appointment:write";
        public const string CheckIn = "appointment:checkin";
    }

    public static class Queue
    {
        public const string Read = "queue:read";
        public const string Write = "queue:write";
        public const string Call = "queue:call";
    }

    public static class Consult
    {
        public const string Write = "consult:write";
    }

    public static class Vitals
    {
        public const string Write = "vitals:write";
    }

    public static class Prescription
    {
        public const string Write = "rx:write";
    }

    public static class Schedule
    {
        public const string Read = "schedule:read";
        public const string Write = "schedule:write";
    }

    public static class Dashboard
    {
        public const string Read = "dashboard:read";
    }

    public static class Analytics
    {
        public const string Read = "analytics:read";
    }

    public static class Payment
    {
        public const string Collect = "payment:collect";
        public const string Refund = "payment:refund";

        /// <summary>Withheld from <c>clinic_admin</c>; owner only.</summary>
        public const string Payout = "billing:payout";
    }

    public static class Audit
    {
        public const string Read = "audit:read";
    }

    /// <summary>
    /// Marker for the customer-facing surface. Customers hold no <c>resource:action</c> staff
    /// scopes; <c>/portal/*</c> is additionally constrained to the pets this account cares for
    /// (resource-level authorization, not scope-level).
    /// </summary>
    public const string Portal = "portal";
}
