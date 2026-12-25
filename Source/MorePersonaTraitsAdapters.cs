using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;

namespace OMWPersonaDevouringPawn
{
    internal static class MorePersonaTraitsAdapters
    {
        private const string OnHitExtension = "MorePersonaTraits.Extensions.WeaponTraitOnHitExtension";
        private const string OnKillExtension = "MorePersonaTraits.Extensions.WeaponTraitOnKillExtension";

        public static bool ApplyOnHit(WeaponTraitDef trait, Pawn attacker, Thing target)
        {
            if (trait?.modExtensions == null || attacker == null || target == null)
            {
                return false;
            }

            bool foundExtension = false;
            foreach (DefModExtension extension in trait.modExtensions)
            {
                if (extension?.GetType().FullName != OnHitExtension)
                {
                    continue;
                }

                foundExtension = true;
                if (!FieldInfoCache.Get(extension, "OnHitWorkers", out object workersObject) || !(workersObject is IEnumerable workers))
                {
                    continue;
                }

                float roll = Rand.Value;
                foreach (object worker in workers)
                {
                    if (worker == null || roll > FieldInfoCache.GetFloat(worker, "ProcChance", 1f))
                    {
                        continue;
                    }

                    try
                    {
                        MethodInfo onHitEffect = worker.GetType().GetMethod(
                            "OnHitEffect",
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                            null,
                            new[] { typeof(Thing), typeof(Thing) },
                            null);
                        if (onHitEffect == null)
                        {
                            Log.Warning($"[Persona Devouring Pawn] MPT on-hit adapter could not find OnHitEffect on {worker.GetType().FullName}.");
                            continue;
                        }

                        onHitEffect.Invoke(worker, new object[] { target, attacker });
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"[Persona Devouring Pawn] MPT on-hit adapter failed for {trait.defName}: {ex}");
                    }
                }
            }

            return foundExtension;
        }

        public static bool ApplyOnKill(WeaponTraitDef trait, Pawn victim)
        {
            if (trait?.modExtensions == null)
            {
                return false;
            }

            bool foundExtension = false;
            foreach (DefModExtension extension in trait.modExtensions)
            {
                if (extension?.GetType().FullName != OnKillExtension)
                {
                    continue;
                }

                foundExtension = true;
                HediffDef hediffDef = FieldInfoCache.GetDef<HediffDef>(extension, "HediffDef");
                if (hediffDef == null || victim?.health?.hediffSet == null)
                {
                    continue;
                }

                victim.health.hediffSet.AddDirect(HediffMaker.MakeHediff(hediffDef, victim));
            }

            return foundExtension;
        }
    }
}
