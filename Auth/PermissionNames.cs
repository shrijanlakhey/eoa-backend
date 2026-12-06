namespace EoaBackend.Auth;

public static class PermissionNames
{
    public const string RolesManage = "roles.manage";
    public const string PermissionsManage = "permissions.manage";

    //Users
    public const string UsersRead = "users.read";
    public const string UsersCreate = "users.create";
    public const string UsersUpdate = "users.update";
    public const string UsersDelete = "users.delete";
    public const string UsersResetPassword = "users.reset-password";

    // Organization
    public const string EmployeesRead = "employees.read";
    public const string EmployeesCreate = "employees.create";
    public const string EmployeesUpdate = "employees.update";
    public const string EmployeesDelete = "employees.delete";

    public const string DocumentsRead = "documents.read";
    public const string DocumentsCreate = "documents.create";
    public const string DocumentsUpdate = "documents.update";
    public const string DocumentsDelete = "documents.delete";

    public const string DepartmentsRead = "departments.read";
    public const string DepartmentsManage = "departments.manage";

    public const string DesignationsRead = "designations.read";
    public const string DesignationsManage = "designations.manage";

    public const string EmploymentTypesRead = "employment-types.read";
    public const string EmploymentTypesManage = "employment-types.manage";

    // Leave
    public const string LeaveRequestRead = "leave-request.read";
    public const string LeaveRequestCreate = "leave-request.create";
    public const string LeaveRequestUpdate = "leave-request.update";
    public const string LeaveRequestDelete = "leave-request.delete";
    public static readonly string[] All =
    [
        UsersRead,
        UsersCreate,
        UsersUpdate,
        UsersDelete,
        UsersResetPassword,
        EmployeesRead,
        EmployeesCreate,
        EmployeesUpdate,
        EmployeesDelete,
        DocumentsRead,
        DocumentsCreate,
        DocumentsUpdate,
        DocumentsDelete,
        DepartmentsRead,
        DepartmentsManage,
        DesignationsRead,
        DesignationsManage,
        EmploymentTypesRead,
        EmploymentTypesManage,
        LeaveRequestRead,
        LeaveRequestCreate,
        LeaveRequestUpdate,
        LeaveRequestDelete,
        RolesManage,
        PermissionsManage,
    ];
}
