using System.Collections.Generic;
using UnityEngine;

namespace DealGame
{
    public class GoodsItem
    {
        public string Name;
        public int Price;
        public Color Color;
        public int Grade = -1;
        public Sprite Image;
    }

    public class CommissionWork
    {
        public readonly List<MaterialPiece> Loaded = new List<MaterialPiece>();
        public int Countdown;
        public int Grade = -1;
        public string CraftName;
        public GoodsItem Pending;
    }

    public class DayLedger
    {
        public int Day;
        public int Income;
        public int Expense;
    }

    public class MaterialPiece
    {
        public string Name;
        public int Grade;
    }

    public static class RunState
    {
        public const int StartingMoney = 500;
        public static bool Session;
        public static int Day = 1;
        public static string Clock = "08:00";
        public static int Money;
        public static int Action = 4;
        public static int ActionMax = 4;
        public static int Bag;
        public static int BagMax = 10;
        public static bool HasDeck;
        public static readonly List<CardDefinition> Deck = new List<CardDefinition>();
        public static readonly HashSet<string> TakenSpots = new HashSet<string>();
        public const int WarehouseCapacity = 24;
        public const int ShelfCapacity = 3;
        public static readonly GoodsItem[] WarehouseItems = new GoodsItem[WarehouseCapacity];
        public static readonly GoodsItem[] ShelfItems = new GoodsItem[ShelfCapacity];
        public static bool StockReady;
        public static int SaleSlot = -1;
        public static readonly List<MaterialPiece> Materials = new List<MaterialPiece>();
        public static readonly Dictionary<string, CommissionWork> Commissions = new Dictionary<string, CommissionWork>();
        public static readonly List<GoodsItem> FreshCrafts = new List<GoodsItem>();
        public static int IncomeToday;
        public static int ExpenseToday;
        public static bool SettlementReady;
        public static readonly List<DayLedger> DayHistory = new List<DayLedger>();

        public static bool SpotTaken(string spot)
        {
            return !string.IsNullOrEmpty(spot) && TakenSpots.Contains(spot);
        }

        public static void Ensure(int day, string clock, int money, int action, int actionMax, int bag, int bagMax)
        {
            if (Session)
                return;
            Day = day < 1 ? 1 : day;
            Clock = string.IsNullOrEmpty(clock) ? "08:00" : clock;
            Money = money <= 0 ? StartingMoney : money;
            Action = action;
            ActionMax = actionMax < 1 ? 1 : actionMax;
            Bag = bag;
            BagMax = bagMax < 1 ? 1 : bagMax;
            Session = true;
        }

        public static void Ensure(int day, string clock, int money)
        {
            Ensure(day, clock, money, Action, ActionMax, Bag, BagMax);
        }

        public static bool TrySpendAction(int cost = 1)
        {
            if (cost < 1)
                return true;
            if (Action < cost)
                return false;
            Action -= cost;
            TickCommissions();
            if (Action <= 0)
                SettlementReady = true;

            return true;
        }

        public static void NoteIncome(int amount)
        {
            if (amount > 0)
                IncomeToday += amount;
        }

        public static void NoteExpense(int amount)
        {
            if (amount > 0)
                ExpenseToday += amount;
        }

        public static void ConfirmSettlement()
        {
            DayHistory.Add(new DayLedger
            {
                Day = Day,
                Income = IncomeToday,
                Expense = ExpenseToday,
            });
            if (DayHistory.Count > 14)
                DayHistory.RemoveAt(0);
            IncomeToday = 0;
            ExpenseToday = 0;
            Day += 1;
            Action = ActionMax < 1 ? 4 : ActionMax;
            SettlementReady = false;
        }

        public static bool TryTakeJob(string spot, string job)
        {
            if (string.IsNullOrEmpty(spot) || string.IsNullOrEmpty(job) || SpotTaken(spot))
                return false;
            if (!TrySpendAction(1))
                return false;
            TakenSpots.Add(spot);
            return true;
        }

        public static void SaveDeck(IList<CardDefinition> cards)
        {
            Deck.Clear();
            if (cards != null)
            {
                for (int i = 0; i < cards.Count; i++)
                {
                    var card = cards[i];
                    if (card != null && !card.isPressureCard)
                        Deck.Add(card);
                }
            }

            HasDeck = true;
        }

        public static List<CardDefinition> CopyDeck()
        {
            return new List<CardDefinition>(Deck);
        }

        public static void SeedGoods(string[] names, int[] prices, Color[] colors)
        {
            if (StockReady)
                return;
            if (SeedFromCatalog(colors))
            {
                StockReady = true;
                return;
            }

            int count = names != null ? names.Length : 0;
            for (int i = 0; i < WarehouseItems.Length && i < count; i++)
            {
                WarehouseItems[i] = new GoodsItem
                {
                    Name = names[i],
                    Price = prices != null && i < prices.Length ? prices[i] : 0,
                    Color = colors != null && i < colors.Length ? colors[i] : Color.white,
                };
            }

            StockReady = true;
        }

        static bool SeedFromCatalog(Color[] colors)
        {
            var catalog = GoodsCatalog.Load();
            if (catalog == null || catalog.items == null || catalog.items.Count == 0)
                return false;

            int slot = 0;
            for (int i = 0; i < catalog.items.Count && slot < WarehouseItems.Length; i++)
            {
                var entry = catalog.items[i];
                if (entry == null)
                    continue;
                WarehouseItems[slot] = new GoodsItem
                {
                    Name = string.IsNullOrEmpty(entry.name) ? "商品" : entry.name,
                    Price = entry.initialPrice < 0 ? 0 : entry.initialPrice,
                    Color = colors != null && slot < colors.Length ? colors[slot] : Color.white,
                    Image = entry.image,
                };
                slot++;
            }

            return slot > 0;
        }

        public static bool HasShelfItem()
        {
            return FirstShelfIndex() >= 0;
        }

        public static int FirstShelfIndex()
        {
            for (int i = 0; i < ShelfItems.Length; i++)
            {
                if (ShelfItems[i] != null)
                    return i;
            }

            return -1;
        }

        public static bool TryArmSale()
        {
            SaleSlot = FirstShelfIndex();
            return SaleSlot >= 0;
        }

        public static GoodsItem CurrentSale()
        {
            if (SaleSlot < 0 || SaleSlot >= ShelfItems.Length)
                return null;
            return ShelfItems[SaleSlot];
        }

        public static void CompleteSale(bool sold)
        {
            if (sold && SaleSlot >= 0 && SaleSlot < ShelfItems.Length)
                ShelfItems[SaleSlot] = null;
            SaleSlot = -1;
        }

        public static List<MaterialPiece> GatherMaterials(string materialName)
        {
            var found = new List<MaterialPiece>();
            if (string.IsNullOrEmpty(materialName))
                materialName = "材料";
            int count = RollDropCount();
            for (int i = 0; i < count; i++)
            {
                var piece = new MaterialPiece
                {
                    Name = materialName,
                    Grade = RollMaterialGrade(),
                };
                Materials.Add(piece);
                found.Add(piece);
            }

            return found;
        }

        public static CommissionWork CommissionFor(string title)
        {
            if (string.IsNullOrEmpty(title))
                title = "委托";
            CommissionWork work;
            if (!Commissions.TryGetValue(title, out work))
            {
                work = new CommissionWork();
                Commissions.Add(title, work);
            }

            return work;
        }

        public static bool TryLoadMaterial(string title, string materialName, MaterialPiece piece, out string reason)
        {
            reason = null;
            var work = CommissionFor(title);
            if (work.Countdown > 0 || work.Pending != null)
            {
                reason = "正在制作";
                return false;
            }

            if (piece == null || piece.Name != materialName)
            {
                reason = "需要" + materialName;
                return false;
            }

            if (work.Loaded.Count >= 3)
            {
                reason = "已经放满";
                return false;
            }

            if (work.Loaded.Count > 0 && work.Loaded[0].Grade != piece.Grade)
            {
                reason = "等级不同";
                return false;
            }

            if (!Materials.Remove(piece))
            {
                reason = "材料不在仓库";
                return false;
            }

            work.Loaded.Add(piece);
            work.Grade = piece.Grade;
            return true;
        }

        public static bool TryReturnMaterial(string title, MaterialPiece piece)
        {
            var work = CommissionFor(title);
            if (work.Countdown > 0 || piece == null || !work.Loaded.Remove(piece))
                return false;
            Materials.Add(piece);
            if (work.Loaded.Count == 0)
                work.Grade = -1;
            return true;
        }

        public static bool TryBeginCommission(string title, string craftName)
        {
            var work = CommissionFor(title);
            if (work.Countdown > 0 || work.Pending != null || work.Loaded.Count < 3)
                return false;
            if (!TrySpendAction(1))
                return false;
            work.Loaded.Clear();
            work.CraftName = string.IsNullOrEmpty(craftName) ? "工艺品" : craftName;
            work.Countdown = CommissionTime(work.Grade);
            return true;
        }

        public static int CommissionTime(int grade)
        {
            if (grade <= 0)
                return 1;
            if (grade == 1)
                return 2;
            return 3;
        }

        public static void FlushCrafts()
        {
            foreach (var pair in Commissions)
                StorePending(pair.Value);
        }

        static void TickCommissions()
        {
            foreach (var pair in Commissions)
            {
                var work = pair.Value;
                if (work.Countdown <= 0)
                {
                    StorePending(work);
                    continue;
                }

                work.Countdown--;
                if (work.Countdown == 0)
                    FinishCommission(work);
            }
        }

        static void FinishCommission(CommissionWork work)
        {
            if (work.Pending == null)
            {
                int grade = work.Grade < 0 ? 0 : work.Grade;
                work.Pending = new GoodsItem
                {
                    Name = string.IsNullOrEmpty(work.CraftName) ? "工艺品" : work.CraftName,
                    Price = CraftPrice(grade),
                    Color = CraftColor(grade),
                    Grade = grade,
                };
            }

            StorePending(work);
        }

        static void StorePending(CommissionWork work)
        {
            if (work.Pending == null)
                return;
            for (int i = 0; i < WarehouseItems.Length; i++)
            {
                if (WarehouseItems[i] != null)
                    continue;
                WarehouseItems[i] = work.Pending;
                FreshCrafts.Add(work.Pending);
                work.Pending = null;
                work.Grade = -1;
                work.CraftName = null;
                return;
            }
        }

        static int CraftPrice(int grade)
        {
            if (grade <= 0)
                return 100;
            if (grade == 1)
                return 300;
            return 600;
        }

        static Color CraftColor(int grade)
        {
            if (grade <= 0)
                return new Color(0.55f, 0.55f, 0.55f, 1f);
            if (grade == 1)
                return new Color(0.25f, 0.45f, 0.82f, 1f);
            return new Color(0.80f, 0.64f, 0.28f, 1f);
        }

        static int RollDropCount()
        {
            float roll = Random.value;
            if (roll < 0.30f)
                return 1;
            if (roll < 0.70f)
                return 2;
            return 3;
        }

        static int RollMaterialGrade()
        {
            float roll = Random.value;
            if (roll < 0.30f)
                return 0;
            if (roll < 0.70f)
                return 1;
            return 2;
        }

        public static void Relocate(bool fromShelf, int fromIndex, bool toShelf, int toIndex)
        {
            GoodsItem[] fromList = fromShelf ? ShelfItems : WarehouseItems;
            GoodsItem[] toList = toShelf ? ShelfItems : WarehouseItems;
            if (fromIndex < 0 || fromIndex >= fromList.Length || toIndex < 0 || toIndex >= toList.Length)
                return;
            if (fromShelf == toShelf && fromIndex == toIndex)
                return;
            GoodsItem moving = fromList[fromIndex];
            if (moving == null)
                return;
            GoodsItem occupant = toList[toIndex];
            toList[toIndex] = moving;
            fromList[fromIndex] = occupant;
        }
    }
}
