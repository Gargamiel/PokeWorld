using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;
using HarmonyLib;

namespace PokeWorld
{
    [HarmonyPatch(typeof(ManhunterPackGenStepUtility))]
    [HarmonyPatch("TryGetAnimalsKind")]
    class ManhunterPackGenStepUtility_TryGetAnimalsKind_Patch
    {
        public static bool Prefix(float __0, PlanetTile __1, out PawnKindDef __2, ref bool __result)
        {
            if (!PokeWorldSettings.OkforPokemon())
            {
                __2 = null;
                return true;
            }

            int tile = __1.Valid ? __1.tileId : -1;
            List<PawnKindDef> list = new List<PawnKindDef>();
            for (int i = 0; i < 50; i++)
            {
                if (!Pokemon_ManhunterPackIncidentUtility.TryFindManhunterAnimalKind(__0, tile, out list))
                {
                    continue;
                }
                break;
            }
            if (list.Count <= 0)
            {
                for (int j = 0; j < 50; j++)
                {
                    if (!Pokemon_ManhunterPackIncidentUtility.TryFindManhunterAnimalKind(__0, -1, out list))
                    {
                        continue;
                    }
                    break;
                }
            }
            if (list.Count <= 0)
            {
                __2 = null;
                __result = false;
            }
            else
            {
                __2 = list.RandomElement();
                __result = true;
            }
            return false;
        }
    }
}
