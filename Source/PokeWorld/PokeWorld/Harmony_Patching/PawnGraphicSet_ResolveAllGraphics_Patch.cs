using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace PokeWorld
{
    [HarmonyPatch(typeof(PawnRenderer), "get_BodyGraphic")]
    class PawnGraphicSet_ResolveAllGraphics_Patch
    {
        private static readonly FieldInfo PawnField = AccessTools.Field(typeof(PawnRenderer), "pawn");

        static void Postfix(PawnRenderer __instance, ref Graphic __result)
        {
            if (__result == null || PawnField == null || __result.data == null || string.IsNullOrEmpty(__result.path))
            {
                return;
            }

            Pawn pawn = PawnField.GetValue(__instance) as Pawn;
            CompPokemon compPokemon = pawn?.TryGetComp<CompPokemon>();
            if (compPokemon == null)
            {
                return;
            }

            string suffix = GetTextureSuffix(compPokemon);
            if (suffix.Length == 0 || __result.path.EndsWith(suffix))
            {
                return;
            }

            GraphicData graphicData = new GraphicData();
            graphicData.CopyFrom(__result.data);
            graphicData.texPath = __result.path + suffix;
            __result = graphicData.Graphic;
        }

        private static string GetTextureSuffix(CompPokemon compPokemon)
        {
            string texPathSuffix = string.Empty;
            if (compPokemon.formTracker != null)
            {
                texPathSuffix += compPokemon.formTracker.GetCurrentFormKey();
            }
            if (compPokemon.shinyTracker != null && compPokemon.shinyTracker.isShiny)
            {
                texPathSuffix += "Shiny";
            }
            return texPathSuffix;
        }
    }
}
