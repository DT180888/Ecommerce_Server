namespace ECommerce_API.Common.Security;

public static class Permissions
{
    public const string ClaimType = "permission";

    public static class Dashboard
    {
        public const string View = "Permissions.Dashboard.View";
    }

    public static class Products
    {
        public const string View = "Permissions.Products.View";
        public const string Create = "Permissions.Products.Create";
        public const string Edit = "Permissions.Products.Edit";
        public const string Delete = "Permissions.Products.Delete";
    }

    public static class Orders
    {
        public const string View = "Permissions.Orders.View";
        public const string Create = "Permissions.Orders.Create";
        public const string Edit = "Permissions.Orders.Edit";
        public const string Delete = "Permissions.Orders.Delete";
    }

    public static class Users
    {
        public const string View = "Permissions.Users.View";
        public const string Edit = "Permissions.Users.Edit";
        public const string ManageRoles = "Permissions.Users.ManageRoles";
    }

    public static class Roles
    {
        public const string View = "Permissions.Roles.View";
        public const string Create = "Permissions.Roles.Create";
        public const string Edit = "Permissions.Roles.Edit";
        public const string Delete = "Permissions.Roles.Delete";
    }

    public static class Promotions
    {
        public const string View = "Permissions.Promotions.View";
        public const string Create = "Permissions.Promotions.Create";
        public const string Edit = "Permissions.Promotions.Edit";
        public const string Delete = "Permissions.Promotions.Delete";
    }

    public static class Reports
    {
        public const string View = "Permissions.Reports.View";
        public const string Export = "Permissions.Reports.Export";
    }

    public static class Crm
    {
        public const string ViewProfile360     = "Permissions.Crm.ViewProfile360";
        public const string ManageNotes        = "Permissions.Crm.ManageNotes";
        public const string ManageTags         = "Permissions.Crm.ManageTags";
        public const string ViewAbandonedCarts = "Permissions.Crm.ViewAbandonedCarts";
        public const string TriggerCartRecovery= "Permissions.Crm.TriggerCartRecovery";
        public const string ModerateReviews    = "Permissions.Crm.ModerateReviews";

        // Phase 2: Tickets, RMA & Loyalty
        public const string ViewTickets        = "Permissions.Crm.ViewTickets";
        public const string ManageTickets      = "Permissions.Crm.ManageTickets";
        public const string ApproveRma         = "Permissions.Crm.ApproveRma";
        public const string ViewLoyalty        = "Permissions.Crm.ViewLoyalty";
        public const string AdjustPoints       = "Permissions.Crm.AdjustPoints";
        public const string ManageTiers        = "Permissions.Crm.ManageTiers";

        // Phase 3: RFM Segments & Marketing Automation
        public const string ManageSegments     = "Permissions.Crm.ManageSegments";
        public const string ManageAutomation   = "Permissions.Crm.ManageAutomation";
    }

    public static string[] GetAllPermissions()
    {
        return new[]
        {
            Dashboard.View,
            Products.View, Products.Create, Products.Edit, Products.Delete,
            Orders.View, Orders.Create, Orders.Edit, Orders.Delete,
            Users.View, Users.Edit, Users.ManageRoles,
            Roles.View, Roles.Create, Roles.Edit, Roles.Delete,
            Promotions.View, Promotions.Create, Promotions.Edit, Promotions.Delete,
            Reports.View, Reports.Export,
            Crm.ViewProfile360, Crm.ManageNotes, Crm.ManageTags,
            Crm.ViewAbandonedCarts, Crm.TriggerCartRecovery, Crm.ModerateReviews,
            Crm.ViewTickets, Crm.ManageTickets, Crm.ApproveRma,
            Crm.ViewLoyalty, Crm.AdjustPoints, Crm.ManageTiers,
            Crm.ManageSegments, Crm.ManageAutomation
        };
    }
}
