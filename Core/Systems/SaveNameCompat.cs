using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using StarLightRiverZhSand.Content.Abilities;
using Terraria.ModLoader;

namespace StarLightRiverZhSand.Core.Systems
{
	/// <summary>
	/// 旧存档兼容（中文整合版内置）：
	/// 本模组的发布名是 StarLightRiverZhSand，而官方版存档里记录的内容名是 StarlightRiver/xxx。
	/// 内容注册完成后，在 tML 的内容查找表里补一组 StarlightRiver 的键，指向同一批内容，
	/// 让官方版保存的世界、物品与玩家进度在这里直接被识别。
	/// 查找表在模组卸载时会整体清空，这里不需要单独清理。
	/// </summary>
	internal static class SaveNameCompat
	{
		private const string LegacyModName = "StarlightRiver";

		private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;

		private static readonly MethodInfo AddMethod = typeof(SaveNameCompat).GetMethod(nameof(Add), PrivateStatic);
		private static readonly MethodInfo CheckMethod = typeof(SaveNameCompat).GetMethod(nameof(Check), PrivateStatic);

		/// <summary>官方版存档里的能力类型全名（StarlightRiver.…）转为本模组的命名空间。</summary>
		public static string FromLegacyTypeName(string fullName)
		{
			return fullName.StartsWith(LegacyModName + ".", StringComparison.Ordinal)
				? nameof(StarLightRiverZhSand) + fullName.Substring(LegacyModName.Length)
				: fullName;
		}

		/// <summary>保存时把本模组的能力类型全名写回官方版的命名空间。</summary>
		public static string ToLegacyTypeName(string fullName)
		{
			const string prefix = nameof(StarLightRiverZhSand) + ".";

			return fullName.StartsWith(prefix, StringComparison.Ordinal)
				? LegacyModName + fullName.Substring(nameof(StarLightRiverZhSand).Length)
				: fullName;
		}

		public static void Register()
		{
			try
			{
				Mod mod = StarlightRiver.Instance;
				var registered = new HashSet<(Type, IModType)>();
				var kinds = new Dictionary<string, int>();
				var failed = new List<string>();

				// 查找表按“内容种类”分表，枚举时用的种类就是查找表对应的种类（ModTile、ModWall、ModItem…）。
				// 物品、NPC 等另有 ModType&lt;,&gt; 基类约定，一并列出，两种指向同一张表时只记一次。
				void Collect<T>(IEnumerable<T> instances) where T : IModType
				{
					foreach (T instance in instances)
					{
						if (instance.Mod != mod)
							continue;

						foreach (Type lookupType in LookupTypesOf(typeof(T), instance.GetType()))
						{
							if (!registered.Add((lookupType, instance)))
								continue;

							AddMethod.MakeGenericMethod(lookupType).Invoke(null, new object[] { instance });
							kinds[lookupType.Name] = kinds.GetValueOrDefault(lookupType.Name) + 1;

							// 自检：用旧名回查，必须能查到
							if (!(bool)CheckMethod.MakeGenericMethod(lookupType).Invoke(null, new object[] { instance }))
								failed.Add($"lookup failed: {lookupType.Name} {instance.Name}");
						}
					}
				}

				// 物块、墙等种类不出现在统一的“已加载内容”接口里，必须按内容种类逐类枚举。
				// 清单里的每一种都已对着当前 tML 核对过；tML 升级后若有种类变动，这里会直接编译报错。
				Collect(mod.GetContent<ModItem>());
				Collect(mod.GetContent<ModTile>());
				Collect(mod.GetContent<ModWall>());
				Collect(mod.GetContent<ModTileEntity>());
				Collect(mod.GetContent<ModPylon>());
				Collect(mod.GetContent<ModDust>());
				Collect(mod.GetContent<ModBuff>());
				Collect(mod.GetContent<ModGore>());
				Collect(mod.GetContent<ModWaterStyle>());
				Collect(mod.GetContent<ModBackgroundStyle>());
				Collect(mod.GetContent<ModSceneEffect>());
				Collect(mod.GetContent<ModNPC>());
				Collect(mod.GetContent<ModProjectile>());
				Collect(mod.GetContent<ModMount>());
				Collect(mod.GetContent<ModPlayer>());
				Collect(mod.GetContent<ModSystem>());
				Collect(mod.GetContent<ModHair>());
				Collect(mod.GetContent<ModEmoteBubble>());
				Collect(mod.GetContent<ModRarity>());

				mod.Logger.Info($"SaveNameCompat: registered {LegacyModName} aliases for {registered.Count} entries, kinds: {string.Join(", ", kinds.OrderBy(p => p.Key).Select(p => $"{p.Key}={p.Value}"))}");

				if (failed.Count > 0)
					mod.Logger.Warn($"SaveNameCompat: {failed.Count} lookups by legacy name failed: {string.Join("; ", failed.Take(40))}");
			}
			catch (Exception e)
			{
				StarlightRiver.Instance.Logger.Error("SaveNameCompat failed to register legacy names", e);
			}
		}

		private static IEnumerable<Type> LookupTypesOf(Type kind, Type instanceType)
		{
			yield return kind;

			// ModItem、ModNPC、ModPlayer 等通过 ModType&lt;,&gt; 基类约定登记的种类（如 ModSceneEffect 下的 ModBiome）
			for (Type current = instanceType; current != null; current = current.BaseType)
			{
				if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(ModType<,>))
				{
					Type declared = current.GetGenericArguments()[1];

					if (declared != kind && typeof(IModType).IsAssignableFrom(declared))
						yield return declared;

					yield break;
				}
			}
		}

		private static bool Check<T>(IModType instance) where T : IModType
		{
			return ModContent.TryFind<T>(LegacyModName, instance.Name, out _);
		}

		private static void Add<T>(IModType instance) where T : IModType
		{
			var content = (T)instance;
			string legacyFullName = $"{LegacyModName}/{instance.Name}";

			// 全名表：存档与网络同步按“模组名/内容名”查
			if (!ModTypeLookup<T>.dict.ContainsKey(legacyFullName))
				ModTypeLookup<T>.dict[legacyFullName] = content;

			// 分组表：ModContent.TryFind(模组名, 内容名) 查，玩家与世界进度的读取走这里
			if (!ModTypeLookup<T>.tieredDict.TryGetValue(LegacyModName, out var group))
				ModTypeLookup<T>.tieredDict[LegacyModName] = group = new Dictionary<string, T>();

			group[instance.Name] = content;
		}
	}
}
