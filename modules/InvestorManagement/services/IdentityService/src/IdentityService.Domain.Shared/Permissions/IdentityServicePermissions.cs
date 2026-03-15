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
        public const string Orders = Default + ".Orders";
        public const string Market = Default + ".Market";
    }

    public static class Accounting
    {
        public const string Default = GroupName + ".Accounting";
        public const string Nav = Default + ".Nav";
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
}
