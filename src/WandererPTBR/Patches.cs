using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;

namespace WandererPTBR
{
    /// <summary>Patches Harmony (BepInEx 6 IL2CPP) — hooks pinados na Fase 3
    /// (docs/fase3_hooks_b2.md). Regra: patch no METODO DONO da string
    /// (prefix trocando o argumento / postfix trocando o retorno).
    /// O fallback TMP_Text.set_text cobre todo o resto que chega ao TMP.
    /// NUNCA se traduz chave de lookup (contactName/contactID) — só mensagem/exibição.</summary>
    public static class Patches
    {
        // ---------- telefone: funil único de exibição ----------
        [HarmonyPatch(typeof(PhoneMessagingSystem), "CreateAndDisplayMessage")]
        [HarmonyPrefix]
        public static void PMS_CreateAndDisplayMessage_Prefix(ref string message, ref string senderName)
        {
            message = Tradutor.Traduzir(message);
            senderName = Tradutor.Traduzir(senderName); // display-only aqui (lookup já ocorreu antes)
        }

        [HarmonyPatch(typeof(PhoneMessagingSystem), "SendMessageFromContact")]
        [HarmonyPrefix]
        public static void PMS_SendMessageFromContact_Prefix(ref string message)
        {
            message = Tradutor.Traduzir(message);
        }

        [HarmonyPatch(typeof(PhoneMessagingSystem), "SendMessageFromContactWithoutNotification")]
        [HarmonyPrefix]
        public static void PMS_SendWithoutNotification_Prefix(ref string message)
        {
            message = Tradutor.Traduzir(message);
        }

        [HarmonyPatch(typeof(PhoneMessagingSystem), "SendMessageFromContactDelayed")]
        [HarmonyPrefix]
        public static void PMS_SendDelayed_Prefix(ref string message)
        {
            message = Tradutor.Traduzir(message);
        }

        // ---------- telefone: conversa / escolhas ----------
        [HarmonyPatch(typeof(PhoneConversationManager), "SendMessageFromContact")]
        [HarmonyPrefix]
        public static void PCM_SendMessageFromContact_Prefix(ref string message, ref Il2CppStringArray replyOptions)
        {
            message = Tradutor.Traduzir(message);
            if (replyOptions != null)
            {
                for (int i = 0; i < replyOptions.Count; i++)
                    replyOptions[i] = Tradutor.Traduzir(replyOptions[i]);
            }
        }

        // ---------- telefone: toast (só a mensagem; sender fica p/ o fallback) ----------
        [HarmonyPatch(typeof(PhoneConversationManager), "ShowNotification")]
        [HarmonyPrefix]
        public static void PCM_ShowNotification_Prefix(ref string message)
        {
            message = Tradutor.Traduzir(message);
        }

        // ---------- barks NPC: ShowReaction(string, ReactionMood) ----------
        [HarmonyPatch]
        public static class CustomerShowReactionPatch
        {
            public static IEnumerable<MethodBase> TargetMethods()
            {
                return typeof(CustomerNPC).GetMethods(AccessTools.all)
                    .Where(m => m.Name == "ShowReaction"
                        && m.GetParameters().Length == 2
                        && m.GetParameters()[0].ParameterType == typeof(string));
            }

            public static void Prefix(ref string reaction)
            {
                reaction = Tradutor.Traduzir(reaction);
            }
        }

        [HarmonyPatch]
        public static class SellerShowReactionPatch
        {
            public static IEnumerable<MethodBase> TargetMethods()
            {
                return typeof(SellerNPC).GetMethods(AccessTools.all)
                    .Where(m => m.Name == "ShowReaction"
                        && m.GetParameters().Length == 2
                        && m.GetParameters()[0].ParameterType == typeof(string));
            }

            public static void Prefix(ref string reaction)
            {
                reaction = Tradutor.Traduzir(reaction);
            }
        }

        // ---------- objetivos ----------
        [HarmonyPatch(typeof(ObjectiveManager), "ShowGuidance")]
        [HarmonyPrefix]
        public static void ObjectiveManager_ShowGuidance_Prefix(ref string text)
        {
            text = Tradutor.Traduzir(text);
        }

        // ---------- cutscene final ----------
        [HarmonyPatch(typeof(FarewellCutscene), "TypeText")]
        [HarmonyPrefix]
        public static void FarewellCutscene_TypeText_Prefix(ref string fullText)
        {
            fullText = Tradutor.Traduzir(fullText);
        }

        // ---------- meses (existem 2 sobrecargas: pública e privada) ----------
        [HarmonyPatch]
        public static class GetMonthNamePatch
        {
            public static IEnumerable<MethodBase> TargetMethods()
            {
                return typeof(GameTimeManager).GetMethods(AccessTools.all)
                    .Where(m => m.Name == "GetMonthName");
            }

            public static void Postfix(ref string __result)
            {
                __result = Tradutor.Traduzir(__result);
            }
        }

        // ---------- Lote J: data e hora dinamicas (GameTimeManager) ----------
        // GetCurrentDateString()/GetCurrentTimeString() montam data/hora em
        // runtime (dateText/timeText do HUD); o dicionario exato nao cobre os
        // valores variaveis ("May 24", "3.30 P.M"). O postfix recompoe a
        // string a partir do estado (gameDay/gameMonth/currentTime), sem
        // depender do formato EN. Formato PT-BR: "23 de maio" / "15h30".
        // Hipotese (a confirmar em jogo): a exibicao e mes+dia, sem ano —
        // e o valor estatico m_text nas cenas ("May 23" / "11.00 A.M").
        [HarmonyPatch(typeof(GameTimeManager), "GetCurrentDateString")]
        [HarmonyPostfix]
        public static void GameTimeManager_GetCurrentDateString_Postfix(GameTimeManager __instance, ref string __result)
        {
            if (__instance == null) return;
            var pt = Tradutor.FormatarData(__instance.gameDay, __instance.gameMonth);
            if (pt != null) __result = pt;
        }

        [HarmonyPatch(typeof(GameTimeManager), "GetCurrentTimeString")]
        [HarmonyPostfix]
        public static void GameTimeManager_GetCurrentTimeString_Postfix(GameTimeManager __instance, ref string __result)
        {
            if (__instance == null) return;
            var t = __instance.currentTime;
            __result = string.Format("{0}h{1:00}", t.Hours, t.Minutes);
        }

        // ---------- fallback universal: toda escrita de texto no TMP ----------
        // (o jogo escreve no TMP por call virtual — o ISIL mostra 'Call rax';
        // o setter existe no TMPro e o Harmony o intercepta em runtime.)
        [HarmonyPatch(typeof(TMP_Text), "set_text")]
        [HarmonyPrefix]
        public static void TMP_Text_set_text_Prefix(ref string __0)
        {
            __0 = Tradutor.Traduzir(__0);
        }

        // ---------- Revisao SetText (conjunto C) ----------
        // Metodos-prefixo dos overloads de TMP_Text.SetText. Eles NAO
        // levam atributos Harmony: quem os registra e o Plugin.Load,
        // um a um, com AccessTools + harmony.Patch em try/catch —
        // porque um atributo com alvo nao resolvido aborta o PatchAll
        // e derruba o plugin inteiro (provado no boot da v2 com o
        // overload StringBuilder, cujo parametro no interop e o proxy
        // Il2CppSystem.Text.StringBuilder, inalcancavel por
        // System.Text.StringBuilder). Os prefixos traduzem SO o
        // template (argumento 0) via Tradutor.Traduzir(), ANTES da
        // formatacao interna do TMP; os argumentos numericos nunca
        // sao tocados e os tokens {0}/{0:N2} sao preservados (as
        // exatas D-DIN-395/503/504/513 sao os proprios templates).
        // Guarda de reentrancia: se um overload chamasse outro em
        // cadeia, o template ja traduzido nao e reprocessado (a
        // traducao e idempotente — chaves e ancoras sao EN — mas a
        // guarda corta qualquer ciclo teorico).
        [System.ThreadStatic]
        private static bool _dentroSetText;

        private static string TraduzirParaSetText(string s)
        {
            if (_dentroSetText)
                return s;
            _dentroSetText = true;
            try
            {
                return Tradutor.Traduzir(s);
            }
            finally
            {
                _dentroSetText = false;
            }
        }

        public static void TMP_SetText_String_Prefix(ref string __0)
        {
            __0 = TraduzirParaSetText(__0);
        }

        public static void TMP_SetText_StringFloat_Prefix(ref string __0)
        {
            __0 = TraduzirParaSetText(__0);
        }

        public static void TMP_SetText_StringFloat2_Prefix(ref string __0)
        {
            __0 = TraduzirParaSetText(__0);
        }

        public static void TMP_SetText_StringFloat3_Prefix(ref string __0)
        {
            __0 = TraduzirParaSetText(__0);
        }

        public static void TMP_SetText_StringBuilder_Prefix(ref System.Text.StringBuilder __0)
        {
            if (__0 == null)
                return;
            var original = __0.ToString();
            var pt = TraduzirParaSetText(original);
            if (pt != original)
                __0 = new System.Text.StringBuilder(pt);
        }
    }
}
