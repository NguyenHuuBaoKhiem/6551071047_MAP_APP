using HotelManagement.DangNhap;

namespace HotelManagement;

internal static class AppAuth
{
    public static bool IsAdmin => FormDangNhap.CapDoQuyen_DangNhap >= 3;
    public static bool CanManage => FormDangNhap.CapDoQuyen_DangNhap >= 2;
    public static bool RequireManager() => Check(CanManage, "Chức năng này dành cho quản lý và quản trị viên.");
    public static bool RequireAdmin() => Check(IsAdmin, "Chỉ quản trị viên được phép thực hiện thao tác này.");

    private static bool Check(bool allowed, string message)
    {
        if (!allowed) MessageBox.Show(message, "Không có quyền", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return allowed;
    }
}
