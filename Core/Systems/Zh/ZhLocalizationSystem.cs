using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using StarLightRiverZhSand.Content.GUI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.IO;
using System.Text.Json;
using Mono.Cecil.Cil;
using Terraria;
using Terraria.ModLoader;

namespace StarLightRiverZhSand.Core.Systems
{
	/// <summary>
	/// 中文本地化系统（中文整合版内置）：
	/// 1. SetDefault 词典替换：源码硬编码的 DisplayName/Tooltip 不走 hjson，加载后按键表改写为中文
	/// 2. IL 层字符串替换：源码里动态拼接/构造参数等不走本地化的英文串
	/// 3. GUI 文本折行：中文无空格，按 CJK 逐字断行，避免整行溢出
	/// 词典与锚点文件位于 Localization/zh-HansTexts/
	/// </summary>
	internal class ZhLocalizationSystem : ModSystem
	{
		private static readonly Dictionary<string, string> SetDefaultTexts = new();

		private delegate void SetDataOrig(Terraria.NPC npc, string newTitle, string newMessage);
		private delegate void SetDataHook(SetDataOrig orig, Terraria.NPC npc, string newTitle, string newMessage);
		private delegate void SetContentsOrig(TutorialBox self, string text, Asset<Texture2D> image);
		private delegate void SetContentsHook(SetContentsOrig orig, TutorialBox self, string text, Asset<Texture2D> image);


		private static string WrapForUi(string text, int width)
		{
			// 仅简体中文需要 CJK 折行；其他语言保持原版行为
			if (LanguageManager.Instance.ActiveCulture.Name != "zh-Hans")
				return text;

			var sb = new System.Text.StringBuilder(text.Length + 64);
			float lineWidth = 0f;

			// RichText 标签（如 [c/AAFOFF:星光]）整体不可拆，宽度按其内容文本计算
			int pos = 0;

			foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, @"\[[^\[\]]*\]"))
			{
				WrapPlainText(sb, text[pos..m.Index], width, ref lineWidth);
				WrapTag(sb, m.Value, width, ref lineWidth);
				pos = m.Index + m.Length;
			}

			WrapPlainText(sb, text[pos..], width, ref lineWidth);
			return sb.ToString();
		}

		private static void WrapPlainText(System.Text.StringBuilder sb, string text, int width, ref float lineWidth)
		{
			// 纯文本段：CJK 逐字断行（中文无空格，按实测字宽累计）
			foreach (char c in text)
			{
				float charWidth = Terraria.UI.Chat.ChatManager.GetStringSize(Terraria.GameContent.FontAssets.ItemStack.Value, c.ToString(), Microsoft.Xna.Framework.Vector2.One).X;
				if (lineWidth > 0f && lineWidth + charWidth > width)
				{
					sb.Append('\n');
					lineWidth = 0f;
				}
				sb.Append(c);
				lineWidth += charWidth;
			}
		}

		private static void WrapTag(System.Text.StringBuilder sb, string tag, int width, ref float lineWidth)
		{
			// RichText 标签整体不可拆；宽度按标签内可见文本估算（剥掉 [c/XXXXXX:] 控制段）
			string inner = tag;
			int colon = tag.IndexOf(':');
			if (colon >= 1 && tag.StartsWith('['))
				inner = tag[(colon + 1)..].TrimEnd(']');
			float tagWidth = Terraria.UI.Chat.ChatManager.GetStringSize(Terraria.GameContent.FontAssets.ItemStack.Value, inner, Microsoft.Xna.Framework.Vector2.One).X;
			if (lineWidth > 0f && lineWidth + tagWidth > width)
			{
				sb.Append('\n');
				lineWidth = 0f;
			}
			sb.Append(tag);
			lineWidth += tagWidth;
		}

		private static void WrapDialogText(SetDataOrig orig, Terraria.NPC npc, string newTitle, string newMessage)
		{
			orig(npc, newTitle, WrapForUi(newMessage, 500));
		}

		private static void WrapTutorialText(SetContentsOrig orig, TutorialBox self, string text, Asset<Texture2D> image)
		{
			orig(self, WrapForUi(text, 460), image);
		}

		public override void Load()
		{
			InstallTooltipHooks();
			LoadSetDefaultDict();
		}

		public override void PostSetupContent()
		{
			ReplaceSetDefaultTexts();
		}

		private void InstallTooltipHooks()
		{
			// 对话框与教程框的文本折行：本体 ChatManager 按空格断词，中文无空格会整行溢出
			MethodInfo setData = typeof(DialogUI).GetMethod("SetData", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
			if (setData != null)
				MonoModHooks.Add(setData, (SetDataHook)WrapDialogText);
			else
				StarlightRiver.Instance.Logger.Warn("[Zh] 未找到 DialogUI.SetData，对话框折行未安装");

			MethodInfo setContents = typeof(TutorialBox).GetMethod("SetContents", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
			if (setContents != null)
				MonoModHooks.Add(setContents, (SetContentsHook)WrapTutorialText);
			else
				StarlightRiver.Instance.Logger.Warn("[Zh] 未找到 TutorialBox.SetContents，教程折行未安装");

			InstallHardcodedTextHooks();
		}

		private void InstallHardcodedTextHooks()
		{
			var mod = StarlightRiver.Instance;

			// 按键引导弹窗的框宽只有 140px，先按宽度折行再写入常量
			string keybindHint = WrapForUi("你需要设置一些[c/FFCC44:按键]才能使用星光之力！\n\n你可以在这里设置。", 140);

			(string TypeName, string Method, (string En, string Zh)[] Map)[] map =
			[

				("StarLightRiverZhSand.Content.GUI.KeybindHelper", "Draw",
					[("There are some [c/FFCC44:Keybinds] you'll want to set to use your starlight powers!\n\nYou can set them right here.", keybindHint)]),
				("StarLightRiverZhSand.Content.Bosses.GlassMiniboss.GlassweaverFriendly", "AI",
					[("The Glassweaver has moved into the forge!", "织璃者已搬进锻造工坊！")]),
				("StarLightRiverZhSand.Content.GUI.SubmitButton", "Draw",
					[("Submit", "提交")]),
				("StarLightRiverZhSand.Content.Items.Utility.MeteorForcer", "UseItem",
					[("A meteor is bound to fall next...", "下一颗陨石即将坠落……")]),
				("StarLightRiverZhSand.Content.Items.Utility.MoonstoneForcer", "UseItem",
					[("A moonstone is bound to fall next...", "下一颗月光石即将坠落……")]),
				("StarLightRiverZhSand.Content.NPCs.TownUpgrade.LockedUpgrade", "ClickButton",
					[("Seek the voidsmith in hell for more information...", "去地狱寻找虚空铁匠了解更多……")]),
				("StarLightRiverZhSand.Content.NPCs.TownUpgrade.GuideUpgrade", "ClickButton",
					[("No message", "无消息")]),
				("StarLightRiverZhSand.Content.NPCs.TownUpgrade.MerchantUpgrade", "ClickButton",
					[("No message", "无消息")]),
				("StarLightRiverZhSand.Content.Tiles.Permafrost.DoorBombShooter", "SpecialDraw",
					[("Place blocks on", "将方块放置在"), ("BLUE", "蓝色")]),
				("StarLightRiverZhSand.Content.Tiles.Underground.EvasionShrineBullets.EvasionProjectile", "OnHitPlayer",
					[("Skill issue.", "技不如人。")]),
				// Boss Rush 结算界面（Draw 内动态格式串，替换格式串常量，占位符不变）
				("StarLightRiverZhSand.Content.GUI.BossRushScore", "Draw",
				[
					("Results", "结算"),
					("Damage: {0}", "伤害：{0}"),
					("Kills: {0}", "击杀：{0}"),
					("Time: {0}", "用时：{0}"),
					("{0} Hits taken: {1}", "{0} 次受击：{1}"),
					("Multiplier: {0}x", "倍率：{0}x"),
					("Total score: {0}", "总分：{0}"),
				]),
				// 烹饪界面的状态时长
				("StarLightRiverZhSand.Content.GUI.CookingUI", "Draw",
					[("{0}m {1}s duration", "持续 {0} 分 {1} 秒"), ("{0}m {1}s fullness", "饱腹 {0} 分 {1} 秒")]),
				// 近战武器暴击伤害提示与弹药计数行（运行时插值，IL 常量为拼接片段）
				("StarLightRiverZhSand.Core.StarlightItem", "ModifyTooltips",
					[(" critical strike damage", " 点暴击伤害"), ("Uses:", "弹药：")]),
				// 关键词面板引导行（KeywordScanner 与 BuffKeywordScanner 各一处）
				("StarLightRiverZhSand.Core.Systems.KeywordSystem.KeywordScanner", "ModifyTooltips",
					[("[c/AAAAAA:Press UP for more info]", "[c/AAAAAA:按住上键查看关键词说明]")]),
				("StarLightRiverZhSand.Core.Systems.KeywordSystem.BuffKeywordScanner", "ModifyTooltips",
					[("[c/AAAAAA:Press UP for more info]", "[c/AAAAAA:按住上键查看关键词说明]")]),
				// 勋章获得提示与床交互的出生点提示
				("StarLightRiverZhSand.Core.MedalPlayer", "ProbeMedal",
					[("Medal earned!", "获得勋章！")]),
				("StarLightRiverZhSand.Core.Loaders.TileLoading.GenericBed", "RightClick",
					[("Spawn point removed!", "出生点已移除！"), ("Spawn point set!", "出生点已设置！")]),
			// 食物系统：食材描述走构造参数（不走 hjson/SetDefault），逐类替换构造串
			("StarLightRiverZhSand.Content.Items.Food.Cabbage", ".ctor", [("+20 maximum barrier", "+20 最大护障")]),
			("StarLightRiverZhSand.Content.Items.Food.CoffeeBeans", ".ctor", [("+10% critical strike damage\n+20% duration", "+10% 暴击伤害\n+20% 持续时间")]),
			("StarLightRiverZhSand.Content.Items.Food.CrimsonSteak", ".ctor", [("+5% all damage", "+5% 全伤害")]),
			("StarLightRiverZhSand.Content.Items.Food.Dough", ".ctor", [("Food buffs are 30% more effective\n+30% duration", "食物增益效果提高 30%\n+30% 持续时间")]),
			("StarLightRiverZhSand.Content.Items.Food.EaterSteak", ".ctor", [("+10% damage reduction", "+10% 伤害减免")]),
			("StarLightRiverZhSand.Content.Items.Food.Entrails", ".ctor", [("+20% damage and -20% max health\n-20% duration", "+20% 伤害且 -20% 最大生命\n-20% 持续时间")]),
			("StarLightRiverZhSand.Content.Items.Food.FaceSteak", ".ctor", [("+3% critical strike chance", "+3% 暴击率")]),
			("StarLightRiverZhSand.Content.Items.Food.Gelatine", ".ctor", [("+6% damage reduction\n+3 defense", "+6% 伤害减免\n+3 防御")]),
			("StarLightRiverZhSand.Content.Items.Food.GiantMushroom", ".ctor", [("+40 max health", "+40 最大生命")]),
			("StarLightRiverZhSand.Content.Items.Food.MahoganyRoot", ".ctor", [("+12 defense", "+12 防御")]),
			("StarLightRiverZhSand.Content.Items.Food.Rabbit", ".ctor", [("+5% melee damage", "+5% 近战伤害")]),
			("StarLightRiverZhSand.Content.Items.Food.RocketFuel", ".ctor", [("+500% effectiveness\nOnly 10% duration\nYou are afflicted with Warpfire for duration", "+500% 效果强度\n仅 10% 持续时间\n持续时间内你会受到狱火侵扰")]),
			("StarLightRiverZhSand.Content.Items.Food.Toast", ".ctor", [("+5% all damage\n+5% defense", "+5% 全伤害\n+5% 防御")]),
			("StarLightRiverZhSand.Content.Items.Food.BlackPepper", ".ctor", [("Food buffs are 15% more effective", "食物增益效果提高 15%")]),
			("StarLightRiverZhSand.Content.Items.Food.Cashews", ".ctor", [("+5% melee damage\n+1 defense", "+5% 近战伤害\n+1 防御")]),
			("StarLightRiverZhSand.Content.Items.Food.ChocolateGlaze", ".ctor", [("Food buffs are 15% less effective\n+30% duration", "食物增益效果降低 15%\n+30% 持续时间")]),
			("StarLightRiverZhSand.Content.Items.Food.Dressing", ".ctor", [("Food buffs are 5% more effective\nSlightly improved life regeneration\n+10% duration", "食物增益效果提高 5%\n略微提高生命恢复\n+10% 持续时间")]),
			("StarLightRiverZhSand.Content.Items.Food.Flour", ".ctor", [("Regain 1 hp a second", "每秒恢复 1 点生命")]),
			("StarLightRiverZhSand.Content.Items.Food.SeaSalt", ".ctor", [("Food buffs are 10% more effective\nYou can breathe under water", "食物增益效果提高 10%\n可以在水下呼吸")]),
			("StarLightRiverZhSand.Content.Items.Food.SkySprinkles", ".ctor", [("Regen mana on hit\nWip", "命中时恢复魔力\n制作中")]),
			("StarLightRiverZhSand.Content.Items.Food.Sugar", ".ctor", [("No additional effects", "无额外效果")]),
			("StarLightRiverZhSand.Content.Items.Food.TableSalt", ".ctor", [("Food buffs are 5% more effective", "食物增益效果提高 5%")]),
			("StarLightRiverZhSand.Content.Items.Food.Vinegar", ".ctor", [("Food buffs are 5% less effective\n+10% duration", "食物增益效果降低 5%\n+10% 持续时间")]),
			("StarLightRiverZhSand.Content.Items.Food.WhippedCream", ".ctor", [("10% increased movement speed\n-20% duration", "移动速度提高 10%\n-20% 持续时间")]),
			("StarLightRiverZhSand.Content.Items.Food.BrusselSprouts", ".ctor", [("+5% max health", "+5% 最大生命")]),
			("StarLightRiverZhSand.Content.Items.Food.Butter", ".ctor", [("Increased life regeneration speed", "提高生命恢复速度")]),
			("StarLightRiverZhSand.Content.Items.Food.Carrot", ".ctor", [("You gain dangersense", "获得危险感知")]),
			("StarLightRiverZhSand.Content.Items.Food.Cherry", ".ctor", [("Critical hits may cause explosions", "暴击可能引发爆炸")]),
			("StarLightRiverZhSand.Content.Items.Food.DicedMushrooms", ".ctor", [("+20 maximum life", "+20 最大生命")]),
			("StarLightRiverZhSand.Content.Items.Food.Eye", ".ctor", [("+10% critical strike chance", "+10% 暴击率")]),
			("StarLightRiverZhSand.Content.Items.Food.GelBerry", ".ctor", [("+5 mana regeneration", "+5 魔力恢复")]),
			("StarLightRiverZhSand.Content.Items.Food.HealthExtract", ".ctor", [("Heal 50 life on use\nReduces duration of potion sickness slightly", "使用时恢复 50 点生命\n略微缩短药水病的持续时间")]),
			("StarLightRiverZhSand.Content.Items.Food.HoneySyrup", ".ctor", [("Heal 100 life on use\n5% reduced movement speed", "使用时恢复 100 点生命\n移动速度降低 5%")]),
			("StarLightRiverZhSand.Content.Items.Food.IvySalad", ".ctor", [("10% chance to poison with all hits", "所有攻击有 10% 概率使其中毒")]),
			("StarLightRiverZhSand.Content.Items.Food.JumboShrimp", ".ctor", [("+10% damage and movement speed when underwater", "水下时伤害与移动速度提高 10%")]),
			("StarLightRiverZhSand.Content.Items.Food.Lettuce", ".ctor", [("+40 maximum barrier", "+40 最大护障")]),
			("StarLightRiverZhSand.Content.Items.Food.ManaExtract", ".ctor", [("Restore 50 mana on use\nReduces duration of potion sickness slightly", "使用时恢复 50 点魔力\n略微缩短药水病的持续时间")]),
			("StarLightRiverZhSand.Content.Items.Food.Milk", ".ctor", [("+8 defense", "+8 防御")]),
			("StarLightRiverZhSand.Content.Items.Food.StarlightWater", ".ctor", [("Regenerate 4 mana per second constantly", "持续每秒恢复 4 点魔力")]),
			("StarLightRiverZhSand.Content.Items.Food.VertebrateNuggets", ".ctor", [("Heal for 33% of your missing health", "恢复相当于你已损失生命 33% 的生命值")]),
			("StarLightRiverZhSand.Content.Items.Food.Special.BlastoffShake", ".ctor", [("Violently delicious!\nWip", "美味得惊天动地！\n制作中")]),
			("StarLightRiverZhSand.Content.Items.Food.Special.BrandedCoffee", ".ctor", [("Using abilities creates small starseekers that home in on foes based on your held weapon's damage and attack speed\n'The foam on top resembles a four-pointed star'\nWip", "使用能力时会生成小型寻星弹，根据你手中武器的伤害与攻速自动追踪敌人\n「顶部的奶泡形似一颗四角星」\n制作中")]),
			("StarLightRiverZhSand.Content.Items.Food.Special.ButterPancakes", ".ctor", [("+20% duration\nTastes like home", "+20% 持续时间\n尝起来像家的味道")]),
			("StarLightRiverZhSand.Content.Items.Food.Special.CherryBrownie", ".ctor", [("Drip a trail of flaming chocolate, increasing critical strike chance to enemies that have touched it\nWip", "留下一道燃烧的巧克力轨迹，使接触过它的敌人暴击率提高\n制作中")]),
			("StarLightRiverZhSand.Content.Items.Food.Special.CreamySoup", ".ctor", [("Critical strikes reveal the secret of the sauce, horrifying enemies and causing them to deal 50% less damage the next time they hit you.\nWip", "暴击会揭露酱汁的秘密，使敌人惊惧并在下一次命中你时造成 50% 更低伤害\n制作中")]),
			("StarLightRiverZhSand.Content.Items.Food.Special.CrimsonKebab", ".ctor", [("Replaces your blood with Ichor, which reduces armor of enemies that damage you\nWip", "用灵液替换你的血液，伤害你的敌人护甲会被降低\n制作中")]),
			("StarLightRiverZhSand.Content.Items.Food.Special.JungleSalad", ".ctor", [("Grasses and plants have a low chance to drop coins and other pot loot when broken", "破坏草与植物时有较低概率掉落钱币与其他坛罐战利品")]),
			("StarLightRiverZhSand.Content.Items.Food.Special.MushroomSteak", ".ctor", [("Health pickups turn into mushrooms which grow over time, starting at 10 and ending at 80 after 30 seconds\nWip", "生命拾取物会变成随时间生长的蘑菇，从 10 点开始，30 秒后达到 80 点\n制作中")]),
			("StarLightRiverZhSand.Content.Items.Food.Special.Salad", ".ctor", [("+10% movement speed, defense, health, and mana", "+10% 移动速度、防御、生命与魔力")]),
			("StarLightRiverZhSand.Content.Items.Food.Special.ShrimpSandwich", ".ctor", [("Ability to breathe and swim underwater.\nUnderwater enemies have a chance to drop random fish.\n\"It's just that shrimple\"", "可以在水下呼吸与游泳。\n水下敌人有概率掉落随机鱼获。\n「就是这么简单」")]),
			("StarLightRiverZhSand.Content.Items.Food.Special.Slimejelly", ".ctor", [("Release a friendly slime when damaged\nSlimes become passive", "受伤时释放一只友好的史莱姆\n史莱姆变得温和")]),
			("StarLightRiverZhSand.Content.Items.Food.Special.SupportCookies", ".ctor", [("Life and mana pickups restore bonus life and mana", "生命与魔力拾取物会额外恢复生命和魔力")]),
			// 食材分类行与饱腹时长拼接
			("StarLightRiverZhSand.Content.Items.Food.Ingredient", "ModifyTooltips",
				[(" minutes ", " 分钟 "), (" seconds ", " 秒 "), ("Adds ", "为食物增加 "), ("duration to food", " 时长")]),
			("StarLightRiverZhSand.Content.Items.Food.Ingredient", "GetDescription",
				[("Main Course", "主菜"), ("Side Dish", "配菜"), ("Seasonings", "调料"), ("Bonus Effects", "附加效果")]),
			// 成品食物的动态行（材料列表与时长/饱腹）
			("StarLightRiverZhSand.Content.Items.Food.Meal", "ModifyTooltips",
				[(" with ", " 配 "), (" and ", "、"), ("{0}m {1}s duration", "{0}分{1}秒 时长"), ("{0}m {1}s fullness", "{0}分{1}秒 饱腹")]),
			];

			var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
			int hooked = 0;

			foreach (var (typeName, methodName, strings) in map)
			{
				Type type = mod.Code.GetType(typeName);

				if (type == null)
				{
					mod.Logger.Warn($"[Zh] 未找到类 {typeName}，跳过其硬编码文本");
					continue;
				}

				MethodBase[] methods = methodName == ".ctor"
					? [type.GetConstructors(flags).FirstOrDefault()]
					: [.. type.GetMethods(flags).Where(mi => mi.Name == methodName)];

				methods = [.. methods.Where(m => m != null)];

				if (methods.Length == 0)
				{
					mod.Logger.Warn($"[Zh] 未找到方法 {typeName}.{methodName}，跳过其硬编码文本");
					continue;
				}

				foreach (MethodBase method in methods)
				{
					MonoModHooks.Modify(method, il =>
					{
						foreach (var instr in il.Instrs)
						{
							if (instr.OpCode != OpCodes.Ldstr)
								continue;

							foreach (var (en, zh) in strings)
							{
								if ((string)instr.Operand == en)
								{
									instr.Operand = zh;
									break;
								}
							}
						}
					});
				}

				hooked++;
			}

			mod.Logger.Info($"[Zh] 硬编码文本汉化：{hooked}/{map.Length} 个方法已挂钩");
		}

		private void LoadSetDefaultDict()
		{
			try
			{
				using Stream stream = StarlightRiver.Instance.GetFileStream("Localization/zh-HansTexts/hardcoded.json", false);
				string json = new StreamReader(stream).ReadToEnd();
				var entries = JsonSerializer.Deserialize<JsonElement>(json);

				foreach (JsonProperty prop in entries.EnumerateObject())
					SetDefaultTexts[prop.Name] = prop.Value.GetString() ?? string.Empty;

				StarlightRiver.Instance.Logger.Info($"[Zh] SetDefault 词典已加载 {SetDefaultTexts.Count} 条");
			}
			catch (Exception ex)
			{
				StarlightRiver.Instance.Logger.Warn("[Zh] hardcoded.json 加载失败:" + ex.Message);
			}
		}

		private void ReplaceSetDefaultTexts()
		{
			if (SetDefaultTexts.Count == 0 || LanguageManager.Instance.ActiveCulture.Name != "zh-Hans")
				return;

			MethodInfo setValue = typeof(Terraria.Localization.LocalizedText).GetMethod("SetValue",
				BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
			var table = typeof(LanguageManager).GetField("_localizedTexts", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(LanguageManager.Instance)
				as Dictionary<string, Terraria.Localization.LocalizedText>;

			if (setValue == null || table == null)
			{
				StarlightRiver.Instance.Logger.Warn("[Zh] 本地化键表不可访问，SetDefault 词典替换跳过");
				return;
			}

			int replaced = 0;

			foreach (var kv in table)
			{
				if (SetDefaultTexts.TryGetValue(kv.Value.Value, out string zh))
				{
					setValue.Invoke(kv.Value, new object[] { zh });
					replaced++;
				}
			}

			StarlightRiver.Instance.Logger.Info($"[Zh] SetDefault 词典替换 {replaced} 条文本");
		}
	}
}
