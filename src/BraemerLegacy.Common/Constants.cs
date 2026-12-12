using System.Collections.Generic;

namespace BraemerLegacy.Common
{
    // Status IDs must match the comments in db/schema.sql.
    // NB: the same values are hard-coded in several stored procedures and triggers.
    public static class Constants
    {
        public const int ENQ_OPEN = 1;
        public const int ENQ_WORKING = 2;
        public const int ENQ_ON_SUBS = 3;
        public const int ENQ_FIXED = 4;
        public const int ENQ_FAILED = 5;
        public const int ENQ_WITHDRAWN = 6;

        public const int FIX_ON_SUBS = 1;
        public const int FIX_FIXED = 2;
        public const int FIX_FAILED = 3;
        public const int FIX_COMPLETED = 4;

        public const string ROLE_ADMIN = "Admin";
        public const string ROLE_BROKER = "Broker";
        public const string ROLE_DESKHEAD = "DeskHead";
        public const string ROLE_ACCOUNTS = "Accounts";

        public const string SESSION_USERID = "UserID";
        public const string SESSION_USERNAME = "UserName";
        public const string SESSION_FULLNAME = "FullName";
        public const string SESSION_ROLES = "Roles";
        public const string SESSION_DESK = "Desk";

        public static readonly string[] DESKS = { "DRY", "TANKER", "GAS", "CONTAINER" };
        public static readonly string[] COMPANY_TYPES = { "OWNER", "CHARTERER", "TRADER", "OPERATOR", "AGENT" };
        public static readonly string[] KYC_STATUSES = { "PENDING", "APPROVED", "EXPIRED", "REJECTED" };
        public static readonly string[] CHARTER_TYPES = { "VOY", "TC", "COA" };
        public static readonly string[] RATE_BASES = { "PMT", "PDPR", "LUMPSUM", "WS" };
        public static readonly string[] OFFER_TYPES = { "INDICATION", "FIRM", "COUNTER" };
        public static readonly string[] ACTIVITY_TYPES = { "CALL", "EMAIL", "MEETING", "NOTE", "MARKET" };
        public static readonly string[] VESSEL_STATUSES = { "OPEN", "FIXED", "ON_SUBS", "DRYDOCK", "UNKNOWN" };

        public static string EnquiryStatusName(int id)
        {
            switch (id)
            {
                case 1: return "Open";
                case 2: return "Working";
                case 3: return "On Subs";
                case 4: return "Fixed";
                case 5: return "Failed";
                case 6: return "Withdrawn";
                default: return "Unknown";
            }
        }

        public static string FixtureStatusName(int id)
        {
            switch (id)
            {
                case 1: return "On Subs";
                case 2: return "Fixed";
                case 3: return "Failed";
                case 4: return "Completed";
                default: return "Unknown";
            }
        }

        // css class for status badges - yes, presentation logic in Common.
        public static string EnquiryStatusCss(int id)
        {
            switch (id)
            {
                case 1: return "bg-info text-dark";
                case 2: return "bg-primary";
                case 3: return "bg-warning text-dark";
                case 4: return "bg-success";
                case 5: return "bg-danger";
                default: return "bg-secondary";
            }
        }

        public static string FixtureStatusCss(int id)
        {
            switch (id)
            {
                case 1: return "bg-warning text-dark";
                case 2: return "bg-success";
                case 3: return "bg-danger";
                case 4: return "bg-secondary";
                default: return "bg-light";
            }
        }

        public static readonly Dictionary<string, string> RATE_BASIS_LABELS = new Dictionary<string, string>
        {
            { "PMT", "USD/mt" }, { "PDPR", "USD/day" }, { "LUMPSUM", "USD lumpsum" }, { "WS", "Worldscale" }
        };
    }
}
