using SafeGG.Models;

namespace SafeGG.Helpers
{
    public static class ItemImageHelper
    {
        public static string GetDefaultImagePath(Category? category)
        {
            if (category == null)
            {
                return "/images/categories/other.png";
            }

            string categoryName = category.CategoryName?.Trim() ?? string.Empty;

            if (categoryName.Contains("게임머니") || categoryName.Contains("재화"))
                return "/images/categories/currency.png";

            if (categoryName.Contains("무기"))
                return "/images/categories/weapon.png";

            if (categoryName.Contains("방어구"))
                return "/images/categories/armor.png";

            if (categoryName.Contains("장신구") || categoryName.Contains("악세"))
                return "/images/categories/accessory.png";

            if (categoryName.Contains("소모품"))
                return "/images/categories/consumable.png";

            if (categoryName.Contains("재료"))
                return "/images/categories/material.png";

            if (categoryName.Contains("스킨") || categoryName.Contains("의상"))
                return "/images/categories/skin.png";

            if (categoryName.Contains("펫"))
                return "/images/categories/pet.png";

            if (categoryName.Contains("계정") || categoryName.Contains("캐릭터"))
                return "/images/categories/account.png";

            return "/images/categories/other.png";
        }
    }
}
