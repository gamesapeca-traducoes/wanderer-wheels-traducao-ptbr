using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using TMPro;

namespace WandererPTBR
{
    [BepInPlugin("com.pablo.wandererptbr", "Wanderer PT-BR", "1.0.0")]
    public class Plugin : BasePlugin
    {
        public static ManualLogSource LogSource;

        public override void Load()
        {
            LogSource = Log;
            Log.LogInfo($"Wanderer PT-BR 1.0.0 carregado: {Dicionario.Exact.Count} exatas + {Dicionario.Patterns.Length} padroes + SetText.");
            var harmony = new Harmony("com.pablo.wandererptbr");
            harmony.PatchAll(typeof(Patches));
            Log.LogInfo("Wanderer PT-BR: patches Harmony aplicados.");
            // Registro EXPLICITO e isolado dos hooks SetText
            // (conjunto C): um overload por vez, com veredito no log.
            // Uma falha aqui nunca derruba o plugin (o PatchAll acima
            // ja aplicou os patches provados do conjunto B).
            var alvosSetText = new (System.Type[] tipos, string prefixo)[]
            {
                (new System.Type[] { typeof(string) }, "TMP_SetText_String_Prefix"),
                (new System.Type[] { typeof(string), typeof(float) }, "TMP_SetText_StringFloat_Prefix"),
                (new System.Type[] { typeof(string), typeof(float), typeof(float) }, "TMP_SetText_StringFloat2_Prefix"),
                (new System.Type[] { typeof(string), typeof(float), typeof(float), typeof(float) }, "TMP_SetText_StringFloat3_Prefix"),
                (new System.Type[] { typeof(System.Text.StringBuilder) }, "TMP_SetText_StringBuilder_Prefix"),
            };
            foreach (var alvo in alvosSetText)
            {
                var nomes = new System.Text.StringBuilder();
                for (int i = 0; i < alvo.tipos.Length; i++)
                {
                    if (i > 0) nomes.Append(", ");
                    nomes.Append(alvo.tipos[i].Name);
                }
                try
                {
                    var original = AccessTools.Method(typeof(TMP_Text), "SetText", alvo.tipos);
                    if (original == null)
                    {
                        Log.LogInfo("Wanderer PT-BR: hook SetText(" + nomes + "): AUSENTE");
                        continue;
                    }
                    var metodoPrefixo = AccessTools.Method(typeof(Patches), alvo.prefixo);
                    harmony.Patch(original, prefix: new HarmonyMethod(metodoPrefixo));
                    Log.LogInfo("Wanderer PT-BR: hook SetText(" + nomes + "): registrado");
                }
                catch (System.Exception e)
                {
                    Log.LogWarning("Wanderer PT-BR: hook SetText(" + nomes + "): FALHOU - " + e.Message);
                }
            }
        }
    }
}
