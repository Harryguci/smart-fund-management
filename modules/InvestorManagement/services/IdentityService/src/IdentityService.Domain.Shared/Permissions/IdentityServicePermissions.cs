namespace IdentityService.Permissions;

public static class IdentityServicePermissions
{
    public const string GroupName = "SmartFund";

    public static class Investors
    {
        public const string Default = GroupName + ".Investors";
        public const string View = Default + ".View";
        public const string Ekyc = Default + ".Ekyc";
        public const string Accounts = Default + ".Accounts";
    }

    public static class Portfolio
    {
        public const string Default = GroupName + ".Portfolio";
        public const string Funds = Default + ".Funds";
        public const string FundsView = Funds + ".View";
        public const string FundsCreate = Funds + ".Create";
        public const string FundsUpdate = Funds + ".Update";
        public const string FundsDelete = Funds + ".Delete";
        public const string Orders = Default + ".Orders";
        public const string OrdersView = Orders + ".View";
        public const string OrdersCreate = Orders + ".Create";
        public const string OrdersSubmit = Orders + ".Submit";
        public const string OrdersApprove = Orders + ".Approve";
        public const string OrdersReject = Orders + ".Reject";
        public const string OrdersCancel = Orders + ".Cancel";

        public const string Executions = Default + ".Executions";
        public const string ExecutionsRecord = Executions + ".Record";
        public const string ExecutionsOverride = Executions + ".Override";

        public const string Positions = Default + ".Positions";
        public const string PositionsView = Positions + ".View";
        public const string Market = Default + ".Market";

        public const string MarketPriceOverride = Market + ".PriceOverride";
    }

    public static class Accounting
    {
        public const string Default = GroupName + ".Accounting";
        public const string Nav = Default + ".Nav";
        public const string Liabilities = Default + ".Liabilities";
        public const string Reports = Default + ".Reports";
        public const string Flows = Default + ".Flows";
    }

    public static class AI
    {
        public const string Default = GroupName + ".AI";
        public const string Rag = Default + ".Rag";
        public const string Sentiment = Default + ".Sentiment";
        public const string Forecast = Default + ".Forecast";
    }

    public static class Compliance
    {
        public const string Default = GroupName + ".Compliance";
        public const string Risk = Default + ".Risk";
        public const string Audit = Default + ".Audit";
        public const string Alerts = Default + ".Alerts";
    }

    /// <summary>Staff onboarding and specialist access control.</summary>
    public static class Staffing
    {
        public const string Default = GroupName + ".Staffing";
        public const string ApproveSpecialistRegistration = Default + ".ApproveSpecialistRegistration";
    }

    /// <summary>In-app notifications: investor inbox vs admin/specialist operational feed.</summary>
    public static class Notifications
    {
        public const string Default = GroupName + ".Notifications";
        /// <summary>View and mark own notifications (investor portal).</summary>
        public const string View = Default + ".View";
        /// <summary>View operational/role-targeted notifications in admin console.</summary>
        public const string Admin = Default + ".Admin";
    }

    public static class News
    {
        public const string Default = GroupName + ".News";
        public const string View = Default + ".View";
        public const string Management = Default + ".Management";
    }
}
