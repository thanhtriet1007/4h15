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
                "Soi thấu hoa văn bảo an vé số thật và phát hiện ngay Tiền Âm Phủ.",
                450000, "Tool"),
            new ShopUpgradeInfo(
                "iced_tea_jug", "Bình Trà Đá Miễn Phí",
                "Giữ chân dân bến đò ngồi hóng chuyện — tăng +2 Uy Tín và thêm khách mỗi ngày.",
                300000, "Kiosk"),
            new ShopUpgradeInfo(
                "secret_lock", "Hộc Khóa Gầm Bàn Bí Mật",
                "Giấu sổ lô đề & bộ chế vé an toàn tuyệt đối khỏi mắt Công An khi bị kiểm tra.",
                900000, "Underworld"),
            new ShopUpgradeInfo(
                "sharp_razor", "Bộ Dao Lam & Keo Xịn",
                "Tăng +12% độ tinh xảo khi cạo sửa vé giả trong đường dây Lão Bảy.",
                750000, "Underworld"),
            new ShopUpgradeInfo(
                "ceramic_altar", "Tượng Ông Địa Gốm Biên Hòa",
                "Tăng tỷ lệ Tàn Nhang Cuốn Tròn (Điềm Đại Cát) và giảm nhẹ oán khí.",
                1200000, "Altar"),
            new ShopUpgradeInfo(
                "glass_cabinet", "Tủ Kính Kẹp Vé Lớn",
                "Nhập thêm vé đẹp theo Sổ Mơ mỗi sáng, tăng lợi nhuận bán lẻ 20%.",
                1500000, "Kiosk"),
        };

        public static ShopUpgradeInfo GetById(string id) => AllUpgrades.FirstOrDefault(u => u.Id == id);
    }
}
