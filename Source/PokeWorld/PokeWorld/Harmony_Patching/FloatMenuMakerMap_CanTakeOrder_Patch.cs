using HarmonyLib;
using Verse;

namespace PokeWorld
{
    [HarmonyPatch(typeof(Pawn), "get_CanTakeOrder")]
    class FloatMenuMakerMap_CanTakeOrder_Patch
    {
        public static void Postfix(Pawn __instance, ref bool __result)
        {
            if (!__result && __instance.Spawned && __instance.MentalStateDef == null && __instance.TryGetComp<CompPokemon>() != null && PokemonMasterUtility.IsPokemonMasterDrafted(__instance))
            {
                __result = true;
            }
        }
    }
}
