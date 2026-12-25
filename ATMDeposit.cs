using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.Mono;
using HarmonyLib;

namespace Obenseuer_ATMDeposit
{
    // Lets the player deposit money at ATMs, with no deposit fee.
    [BepInPlugin(Guid, "ATM Deposit", "1.0.0")]
    public class ATMDeposit : BaseUnityPlugin
    {
        private const string Guid = "JuanBerta.Obenseuer.ATMDeposit";

        internal static ManualLogSource Log;

        // Banks that were "withdraw only" before this mod changed them, which means ATMs.
        // We remember them because their mode no longer says so after the change.
        internal static readonly HashSet<Bank> Atms = new HashSet<Bank>();

        private void Awake()
        {
            Log = Logger;
            new Harmony(Guid).PatchAll();
            Logger.LogInfo("ATM Deposit loaded.");
        }

        // BankPanel.EnterBank opens the bank screen. "ref" lets us change the mode it was given.
        [HarmonyPatch(typeof(BankPanel), "EnterBank")]
        internal static class EnterBankPatch
        {
            private static void Prefix(Bank bank, ref BankPanel.Mode mode)
            {
                // Useful when testing: shows what each ATM and bank is set to in the game.
                Log.LogInfo("Opening " + bank.BankName + ": mode=" + mode + ", currencies=" + bank.currencies + ", fee up to " + bank.Corruption);

                if (mode != BankPanel.Mode.WithdrawOnly)
                    return;

                Atms.Add(bank);
                // The screen and the deposit code both check the bank's own mode. The game never saves it.
                bank.mode = BankPanel.Mode.Deposit;
                mode = BankPanel.Mode.Deposit;
            }
        }

        // A deposit normally loses a random part, up to bank.Corruption.
        // We set it to 0 only while an ATM transaction runs, then put it back,
        // because Corruption is written to the save file.
        [HarmonyPatch(typeof(Bank), "DepositWithdraw")]
        internal static class NoDepositFeePatch
        {
            // __state carries the original value from the Prefix to the Finalizer.
            private static void Prefix(Bank __instance, out float __state)
            {
                __state = __instance.Corruption;
                if (Atms.Contains(__instance))
                    __instance.Corruption = 0f;
            }

            // A Finalizer runs even if the game's method throws an error.
            private static void Finalizer(Bank __instance, float __state)
            {
                __instance.Corruption = __state;
            }
        }
    }
}
