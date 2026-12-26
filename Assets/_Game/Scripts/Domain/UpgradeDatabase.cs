#pragma warning disable UAL0010, UAL0013 // Pure C# Domain assembly (noEngineReferences: true); AllUpgrades is immutable read-only data.
using System.Collections.Generic;
using System.Linq;

namespace Game4h15.Domain
{
    public static class UpgradeDatabase
    {
        public static readonly List<ShopUpgradeInfo> AllUpgrades = new List<ShopUpgradeInfo>
        {
            new ShopUpgradeInfo(
                "uv_lamp", "Đèn Soi Tia UV",
                "Mở khóa Đèn Pin UV soi hoa văn bảo an vé số thật, tờ 500 ngàn và Tiền Âm Phủ.",
                400000, "Tool"),
            new ShopUpgradeInfo(
                "iced_tea_jug", "Bình Trà Đá Miễn Phí",
                "Giữ chân khách bến đò — hút thêm khách ghé sạp mỗi ngày và giành lại thị phần bến phà.",
                650000, "Kiosk"),
            new ShopUpgradeInfo(
                "secret_lock", "Hộc Khóa Gầm Bàn Bí Mật",
                "Giấu sổ lô đề & bộ dao lam kín tuyệt đối khỏi mắt Công An khi bị kiểm tra đột xuất.",
                850000, "Underworld"),
            new ShopUpgradeInfo(
                "ceramic_altar", "Tượng Ông Địa Gốm Biên Hòa",
                "Tăng điềm Tàn Nhang Cuốn Tròn, thêm manh mối số chiều 15:45 và giữ bến đò êm ả.",
                950000, "Altar"),
            new ShopUpgradeInfo(
                "sharp_razor", "Bộ Dao Lam & Keo Xịn",
                "Nét cạo ngọt và khít giấy hơn hẳn khi làm ăn ngầm cùng đường dây Lão Bảy.",
                1100000, "Underworld"),
            new ShopUpgradeInfo(
                "glass_cabinet", "Tủ Kính Kẹp Vé Lớn",
                "Kẹp thêm vé đẹp theo Sổ Mơ mỗi sáng, nâng mạnh tiền lời trên từng tờ bán lẻ.",
                1400000, "Kiosk"),
        };

        public static ShopUpgradeInfo GetById(string id) => AllUpgrades.FirstOrDefault(u => u.Id == id);
    }
}
