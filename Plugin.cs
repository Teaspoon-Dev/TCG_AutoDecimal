using System;
using System.Linq;
using System.Collections;
using UnityEngine;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace TCG_AutoDecimal
{
    [BepInPlugin("com.teaspoondev.tcg_autodecimal", "TCG AutoDecimal", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        public static Plugin Instance;
        private readonly Harmony _harmony = new Harmony("com.teaspoondev.tcg_autodecimal");

        public static ConfigEntry<bool> ConfigEnableCreditCardAutoDecimal;
        public static ConfigEntry<bool> ConfigEnablePriceSettingShifting;

        private void Awake()
        {
            Instance = this;
            Log = base.Logger;

            ConfigEnableCreditCardAutoDecimal = Config.Bind("General", "EnableCreditCardAutoDecimal", true, "Automatically inserts a decimal point when typing the dollar amount on the credit card checkout screen.");
            ConfigEnablePriceSettingShifting = Config.Bind("General", "EnablePriceSettingShifting", true, "Changes price setting screens to use a cash-register style shifting input (e.g., typing '123' results in '1.23').");
            _harmony.PatchAll();
            Log.LogInfo("TCG AutoDecimal loaded — decimal point will be auto-inserted.");
        }

        internal static void FormatInputField(object instance, string fieldName, ref bool isFormatting)
        {
            if (!ConfigEnablePriceSettingShifting.Value) return;
            if (isFormatting) return;

            try
            {
                var traverse = Traverse.Create(instance);
                var inputField = traverse.Field(fieldName).GetValue();
                
                if (inputField == null) return;

                var inputTraverse = Traverse.Create(inputField);
                string rawText = inputTraverse.Property("text").GetValue<string>();
                
                if (string.IsNullOrEmpty(rawText)) return;

                // Strip non-digits
                string digitsOnly = new string(rawText.Where(char.IsDigit).ToArray());
                if (string.IsNullOrEmpty(digitsOnly))
                {
                    digitsOnly = "0";
                }

                if (long.TryParse(digitsOnly, out long number))
                {
                    string formatted = (number / 100f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                    
                    if (rawText != formatted)
                    {
                        isFormatting = true;
                        inputTraverse.Property("text").SetValue(formatted);
                        isFormatting = false;

                        Instance.StartCoroutine(MoveCaretToEnd(inputField, formatted.Length));
                    }
                }
            }
            catch (Exception ex)
            {
                Log.LogError($"[AutoDecimal] Formatting error: {ex}");
                isFormatting = false;
            }
        }

        internal static IEnumerator MoveCaretToEnd(object inputFieldObj, int length)
        {
            yield return null; // Wait for the end of the current frame/update loop
            try
            {
                var traverse = Traverse.Create(inputFieldObj);
                traverse.Property("stringPosition").SetValue(length);
                traverse.Property("caretPosition").SetValue(length);
            }
            catch { }
        }
    }

    /// <summary>
    /// Patches UI_CreditCardScreen.OnPressNumber to automatically insert the decimal
    /// point once the typed integer value matches the dollar portion of the target total.
    ///
    /// Example: target is $13.56
    ///   - User types 1  → current = 1,  target int = 13 → no match, do nothing
    ///   - User types 3  → current = 13, target int = 13 → match + target has cents → auto decimal!
    ///   - User types 5  → now in cents mode, works as normal
    ///   - User types 6  → done, $13.56 ✓
    ///
    /// Whole dollar amounts (e.g. $13.00) are completely unaffected — no decimal is
    /// inserted and the existing confirm behavior works as before.
    /// </summary>
    [HarmonyPatch(typeof(UI_CreditCardScreen), "OnPressNumber")]
    public class Patch_AutoInsertDecimal
    {
        private static void Postfix(UI_CreditCardScreen __instance)
        {
            if (!Plugin.ConfigEnableCreditCardAutoDecimal.Value) return;

            try
            {
                var traverse = Traverse.Create(__instance);

                // If decimal has already been pressed (manually or by us), nothing to do.
                bool hasDecimal = traverse.Field("m_HasPressedDecimal").GetValue<bool>();
                if (hasDecimal) return;

                // Grab the cashier counter that holds the target total.
                var cashierCounter = traverse.Field("m_CashierCounter").GetValue<InteractableCashierCounter>();
                if (cashierCounter == null) return;

                // Read the target total from the cashier counter.
                double targetTotal = Traverse.Create(cashierCounter).Field("m_TotalScannedItemCost").GetValue<double>();

                // Only auto-insert if the target actually has cents.
                double cents = targetTotal - Math.Floor(targetTotal);
                if (cents < 0.001) return; // Whole dollar — leave existing behavior intact.

                // Compare the integer portion of what the user has typed so far
                // against the integer portion of the target total.
                float currentValue = traverse.Field("m_CurrentNumberValue").GetValue<float>();
                int targetIntPart  = (int)Math.Floor(targetTotal);
                int currentIntPart = (int)currentValue;

                if (currentIntPart == targetIntPart)
                {
                    Plugin.Log.LogDebug($"[AutoDecimal] Auto-inserting decimal: typed={currentIntPart}, target={targetTotal}");

                    // Trigger the decimal button programmatically.
                    traverse.Method("OnPressDecimalBtn").GetValue();
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[AutoDecimal] Patch error: {ex}");
            }
        }
    }

    [HarmonyPatch(typeof(SetItemPriceScreen), "OnInputChanged")]
    public class Patch_SetItemPriceScreen_AutoDecimal
    {
        private static bool _isFormatting = false;

        private static void Postfix(SetItemPriceScreen __instance)
        {
            Plugin.FormatInputField(__instance, "m_SetPriceInput", ref _isFormatting);
        }
    }

    [HarmonyPatch(typeof(CustomerTradeCardScreen), "OnInputChanged")]
    public class Patch_CustomerTradeCardScreen_AutoDecimal
    {
        private static bool _isFormatting = false;

        private static void Postfix(CustomerTradeCardScreen __instance)
        {
            Plugin.FormatInputField(__instance, "m_SetPriceInput", ref _isFormatting);
        }
    }

    [HarmonyPatch(typeof(SetGameEventPriceScreen), "OnInputChanged")]
    public class Patch_SetGameEventPriceScreen_AutoDecimal
    {
        private static bool _isFormatting = false;

        private static void Postfix(SetGameEventPriceScreen __instance)
        {
            Plugin.FormatInputField(__instance, "m_SetPriceInput", ref _isFormatting);
        }
    }

    [HarmonyPatch(typeof(VirtualKeyboardScreenUI), "UpdateOutputText")]
    public class Patch_VirtualKeyboardScreenUI_AutoDecimal
    {
        private static bool _isFormatting = false;

        private static void Prefix(VirtualKeyboardScreenUI __instance)
        {
            if (!Plugin.ConfigEnablePriceSettingShifting.Value) return;
            if (_isFormatting) return;

            try
            {
                var traverse = Traverse.Create(__instance);
                string rawText = traverse.Field("m_CurrentString").GetValue<string>();
                
                if (string.IsNullOrEmpty(rawText)) return;

                string digitsOnly = new string(rawText.Where(char.IsDigit).ToArray());
                if (string.IsNullOrEmpty(digitsOnly))
                {
                    digitsOnly = "0";
                }

                if (long.TryParse(digitsOnly, out long number))
                {
                    string formatted = (number / 100f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                    
                    if (rawText != formatted)
                    {
                        _isFormatting = true;
                        traverse.Field("m_CurrentString").SetValue(formatted);
                        _isFormatting = false;
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[AutoDecimal] VirtualKeyboard formatting error: {ex}");
                _isFormatting = false;
            }
        }
    }
}
