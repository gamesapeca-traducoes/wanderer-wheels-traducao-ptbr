using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WandererPTBR
{
    /// <summary>Traduz uma string do jogo (EN) para PT-BR via dicionario exato
    /// e, na falta dele, por padroes de formato (ex.: "Trash Remaining: {0}").
    /// Devolve a entrada intacta quando nao ha traducao (nunca quebra exibicao).</summary>
    public static class Tradutor
    {
        private sealed class Regra
        {
            public Regex Rx;
            public Dicionario.Padrao Padrao;
        }

        private static readonly List<Regra> _patterns = new List<Regra>();
        private static readonly HashSet<string> _patternLogged = new HashSet<string>();

        static Tradutor()
        {
            foreach (var p in Dicionario.Patterns)
                _patterns.Add(new Regra { Rx = new Regex(p.Rx), Padrao = p });
        }

        // ---------- Lote J: meses e data PT-BR ----------
        private static readonly string[] MesesPT = {
            "janeiro", "fevereiro", "março", "abril", "maio", "junho",
            "julho", "agosto", "setembro", "outubro", "novembro", "dezembro"
        };

        /// <summary>Data PT-BR "23 de maio" a partir de dia/mes do jogo.
        /// Devolve null se o mes for invalido (o chamador mantem o original).</summary>
        public static string FormatarData(int dia, int mes)
        {
            if (mes < 1 || mes > 12 || dia < 1 || dia > 31) return null;
            return dia + " de " + MesesPT[mes - 1];
        }

        // ---------- Lote P: hora 12h -> 24h (telas fora do GameTimeManager) ----------
        private static readonly Regex RxHora12h = new Regex(@"^(\d{1,2}):(\d{2})\s*(AM|PM)$");

        /// <summary>Converte "06:00 AM" em "06h00" e "07:30 PM" em "19h30".
        /// Devolve null quando a string nao e uma hora 12h isolada.</summary>
        public static string ConverterHora12h(string s)
        {
            var m = RxHora12h.Match(s);
            if (!m.Success) return null;
            int h = int.Parse(m.Groups[1].Value);
            int min = int.Parse(m.Groups[2].Value);
            if (m.Groups[3].Value == "PM") { if (h != 12) h += 12; }
            else if (h == 12) h = 0;
            return h.ToString("00") + "h" + min.ToString("00");
        }

        // ---------- Lote Q: data EN "April 12" -> "12 de abril" ----------
        private static readonly Regex RxDataEN = new Regex(@"^(January|February|March|April|May|June|July|August|September|October|November|December)\s+(\d{1,2})$");
        private static readonly string[] MesesEN = {
            "January", "February", "March", "April", "May", "June",
            "July", "August", "September", "October", "November", "December"
        };

        /// <summary>Converte "April 12" em "12 de abril". Devolve null fora desse formato.</summary>
        public static string ConverterDataEN(string s)
        {
            var m = RxDataEN.Match(s);
            if (!m.Success) return null;
            int mes = System.Array.IndexOf(MesesEN, m.Groups[1].Value);
            if (mes < 0) return null;
            return int.Parse(m.Groups[2].Value) + " de " + MesesPT[mes];
        }

        /// <summary>Lote V (correcao estrutural, Opcao A): um grupo capturado por
        /// padrao que seja, ele inteiro, uma chave do dicionario (valores de
        /// conjunto fechado: categorias Art/Book/..., condicoes New/Used/Damaged)
        /// e retraduzido pela exata antes da reinsercao. Grupo sem exata fica
        /// verbatim. Risco registrado no lote: nome proprio igual a uma chave
        /// curta seria traduzido dentro da string composta.</summary>
        private static string TraduzirGrupo(string g)
        {
            return Dicionario.Exact.TryGetValue(g, out var t) ? t : g;
        }

        /// <summary>Revisao SetText (conjunto C): ponto de entrada unico.
        /// Primeiro a traducao direta da string inteira (exata -> hora ->
        /// data -> padroes). Se nada casar e a string tiver varias linhas,
        /// cai para a traducao linha a linha (TraduzirPorLinhas): e o caso
        /// do resumo final do StoryManager, que monta as 4 linhas com
        /// String.Format + String.Concat e atribui o bloco de uma vez ao
        /// TMP por chamada virtual de uma string so (slot +0x558 da
        /// vtable, = set_text; prova no ISIL em
        /// docs/revisao_settext_2026-12-13.md). Os padroes
        /// D-DIN-395/503/504/513 sao ancorados por linha e nao casam com
        /// o bloco inteiro.</summary>
        public static string Traduzir(string s)
        {
            var r = TraduzirDireto(s);
            if (r != s)
                return r;
            if (string.IsNullOrEmpty(s) || s.IndexOf('\n') < 0)
                return s;
            return TraduzirPorLinhas(s);
        }

        /// <summary>Traduz cada segmento terminado em '\n' (o '\n' fica
        /// no segmento: os padroes D-DIN-503/504/513 ancoram nele) e o
        /// segmento final sem '\n', pela traducao direta. Devolve a
        /// string original intacta se nenhum segmento mudar — nunca
        /// altera uma exibicao sem traducao correspondente.</summary>
        private static string TraduzirPorLinhas(string s)
        {
            var sb = new System.Text.StringBuilder();
            bool mudou = false;
            int ini = 0;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] != '\n')
                    continue;
                var seg = s.Substring(ini, i - ini + 1);
                var t = TraduzirDireto(seg);
                if (t != seg)
                    mudou = true;
                sb.Append(t);
                ini = i + 1;
            }
            if (ini < s.Length)
            {
                var seg = s.Substring(ini);
                var t = TraduzirDireto(seg);
                if (t != seg)
                    mudou = true;
                sb.Append(t);
            }
            return mudou ? sb.ToString() : s;
        }

        private static string TraduzirDireto(string s)
        {
            if (string.IsNullOrEmpty(s))
                return s;
            if (Dicionario.Exact.TryGetValue(s, out var t))
                return t;
            var hora = ConverterHora12h(s);
            if (hora != null)
                return hora;
            var data = ConverterDataEN(s);
            if (data != null)
                return data;
            foreach (var regra in _patterns)
            {
                var m = regra.Rx.Match(s);
                if (!m.Success)
                    continue;
                var pt = regra.Padrao.Pt;
                var nums = regra.Padrao.Nums;
                var id = regra.Padrao.Id;
                // reconstrói o formato PT-BR substituindo {n} / {n:spec} pelo grupo
                // correspondente ao placeholder n do formato EN (sem lambda: o
                // MatchEvaluator anotado quebra a compilacao net6.0 aqui - CS0656).
                var sb = new System.Text.StringBuilder();
                int pos = 0;
                foreach (System.Text.RegularExpressions.Match mm in System.Text.RegularExpressions.Regex.Matches(pt, @"\{(\d+)(?::[^}]*)?\}"))
                {
                    sb.Append(pt, pos, mm.Index - pos);
                    int n = int.Parse(mm.Groups[1].Value);
                    int idx = System.Array.IndexOf(nums, n);
                    sb.Append(idx >= 0 && idx + 1 < m.Groups.Count ? TraduzirGrupo(m.Groups[idx + 1].Value) : mm.Value);
                    pos = mm.Index + mm.Length;
                }
                sb.Append(pt, pos, pt.Length - pos);
                var result = sb.ToString();
                if (_patternLogged.Add(id) && Plugin.LogSource != null)
                    Plugin.LogSource.LogInfo($"[padrao {id}] '{s}' -> '{result}'");
                return result;
            }
            return s;
        }
    }
}
