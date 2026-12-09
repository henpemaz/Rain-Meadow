using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Menu;
using RWCustom;
using UnityEngine;
using UnityEngine.Assertions.Must;

namespace RainMeadow
{
    internal static class Utils
    {
        [Obsolete("Use the provided Translator in the class (this.Translate()), pass in a translator to a dependent function, or use the ProcessManager's translator (processManager.rainWorld.inGameTranslator).")]
        public static InGameTranslator Translator => Custom.rainWorld.inGameTranslator;

        [Obsolete("Use the provided Translator in the class (this.Translate()), pass in a translator to a dependent function, or use the ProcessManager's translator (processManager.rainWorld.inGameTranslator).")]
        public static string Translate(string text)
        {
            return Translator.Translate(text);
        }

        public static string GetMeadowTitleFileName(bool isShadow)
        {
            var fileName = isShadow ? "shadow" : "title";

            var translatedfileName = fileName + "_" + Translator.currentLanguage.value.ToLower();

            // Fallback to English
            if (!File.Exists(AssetManager.ResolveFilePath($"illustrations/rainmeadowtitle/{translatedfileName}.png")))
            {
                return fileName + "_english";
            }

            return translatedfileName;
        }

        public static string GetTranslatedLobbyName(string username)
        {
            var lobbyName = Translator.Translate("<USERNAME>'s Lobby");

            return lobbyName.Replace("<USERNAME>", username);
        }


        public static void OpenWebPage(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            try
            {
                if (SteamManager.Instance != null && SteamManager.Instance.m_bInitialized && Steamworks.SteamUtils.IsOverlayEnabled())
                {
                    Steamworks.SteamFriends.ActivateGameOverlayToWebPage(url);
                }
                else
                {
                    Application.OpenURL(url);
                }
            }
            catch (Exception e)
            {
                RainMeadow.Error($"Failed to open web page {url}: {e}");
            }
        }

        public static void Restart(string args = "")
        {
            Process currentProcess = Process.GetCurrentProcess();
            string text = "\"" + currentProcess.MainModule.FileName + "\"";
            IDictionary environmentVariables = Environment.GetEnvironmentVariables(EnvironmentVariableTarget.Process);
            List<string> list = new List<string>();
            foreach (object obj in environmentVariables)
            {
                DictionaryEntry dictionaryEntry = (DictionaryEntry)obj;
                if (dictionaryEntry.Key.ToString().StartsWith("DOORSTOP"))
                {
                    list.Add(dictionaryEntry.Key.ToString());
                }
            }
            foreach (string text2 in list)
            {
                environmentVariables.Remove(text2);
            }
            ProcessStartInfo processStartInfo = new ProcessStartInfo();
            processStartInfo.EnvironmentVariables.Clear();
            foreach (object obj2 in environmentVariables)
            {
                DictionaryEntry dictionaryEntry2 = (DictionaryEntry)obj2;
                processStartInfo.EnvironmentVariables.Add((string)dictionaryEntry2.Key, (string)dictionaryEntry2.Value);
            }
            processStartInfo.UseShellExecute = false;
            processStartInfo.FileName = text;
            processStartInfo.Arguments = string.IsNullOrEmpty(args)
                ? $"{WaitForPidArg} {currentProcess.Id}"
                : $"{args} {WaitForPidArg} {currentProcess.Id}";
            Process.Start(processStartInfo);
            Application.Quit();
        }

        public const string WaitForPidArg = "+meadow_wait_pid";
        private const int WaitForPreviousInstanceTimeoutMs = 10000;

        // creates some issues when trying to rejoin while closing previous game instance, so wait for the PID to close fully
        public static void WaitForPreviousInstance()
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                int idx = Array.IndexOf(args, WaitForPidArg);
                if (idx < 0 || args.Length <= idx + 1 || !int.TryParse(args[idx + 1], out int pid))
                    return;

                RainMeadow.Info($"Waiting for the previous game instance ({pid}) to exit");
                Stopwatch stopwatch = Stopwatch.StartNew();
                bool exited = false;

                while (!exited && stopwatch.ElapsedMilliseconds < WaitForPreviousInstanceTimeoutMs)
                {
                    try
                    {
                        using Process previous = Process.GetProcessById(pid);
                        exited = previous.HasExited;
                    }
                    catch (ArgumentException)
                    {
                        exited = true;
                    }

                    if (!exited)
                        System.Threading.Thread.Sleep(50);
                }

                if (exited)
                    RainMeadow.Info($"Previous game instance exited after {stopwatch.ElapsedMilliseconds}ms");
                else
                    RainMeadow.Error($"Previous game instance ({pid}) did not exit within {WaitForPreviousInstanceTimeoutMs}ms, continuing anyway");
            }
            catch (Exception e)
            {
                RainMeadow.Error(e);
            }
        }

        /// <summary>
        /// Adds a range of items to a list, excluding items which are already in the list.
        /// </summary>
        /// <param name="self">The list to add to.</param>
        /// <param name="items">The range of items to add.</param>
        public static void AddDistinctRange<T>(this IList<T> self, IEnumerable<T> items)
        {
            foreach (var item in items)
            {
                if (self.Contains(item))
                {
                    continue;
                }

                self.Add(item);
            }
        }

        /// <summary>
        /// Trims an occurence of a string from the start of another.
        /// </summary>
        /// <param name="target">String to be trimmed.</param>
        /// <param name="trimString">String to trim from the target.</param>
        /// <returns>The trimmed string.</returns>
        public static string TrimStart(this string target, string trimString)
        {
            if (string.IsNullOrEmpty(trimString))
            {
                return target;
            }

            var result = target;

            while (result.StartsWith(trimString))
            {
                result = result.Substring(trimString.Length);
            }

            return result;
        }

        /// <summary>
        /// Take elements from an enumerable from startIndex to (endIndex - 1) inclusive.
        /// </summary>
        /// <param name="enumerable">The enumerable to take from.</param>
        /// <param name="startIndex">The start index (inclusive).</param>
        /// <param name="endIndex">The end index (exclusive).</param>
        /// <returns>The taken elements.</returns>
        public static List<T> TakeFromTo<T>(this IEnumerable<T> enumerable, int startIndex, int endIndex)
        {
            var fromStart = enumerable.Skip(startIndex).ToList();

            var toTake = endIndex - startIndex;

            return fromStart.Take(toTake).ToList();
        }

        public static Color SafeHexToColor(string hex)
        {
            try
            {
                if (hex != "000000")
                    return Custom.hexToColor(hex);
            }
            catch (Exception) { }
            return new Color(0.01f, 0.01f, 0.01f, 1f);
        }

        public static int RealPing(int ping) => Math.Max(1, ping - 16);
        public static Color RealPingColor(int realping) => Color.Lerp((realping > 200 ? Color.red : realping > 100 ? Color.yellow : Color.green), MenuColorEffect.rgbVeryDarkGrey, 0.65f);
    
        
        public static byte FloatToEvenlyCut8Bits(float value, float min, float max)
            => (byte)Mathf.Floor(Mathf.InverseLerp(min, max, value) * byte.MaxValue);
        public static float EvenCutToFloat(byte value, float min, float max)
            => Mathf.Lerp(min, max, value/(float)byte.MaxValue);
        public static bool EqualEventlyCut8Bits(float a, float b, float min, float max)
            => FloatToEvenlyCut8Bits(a, min, max) == FloatToEvenlyCut8Bits(b, min, max);

        public static ushort FloatToEvenlyCut16Bits(float value, float min, float max)
            => (ushort)Mathf.Floor(Mathf.InverseLerp(min, max, value) * ushort.MaxValue);
        public static float EvenCutToFloat(ushort value, float min, float max)
            => Mathf.Lerp(min, max, value/(float)ushort.MaxValue);
        public static bool EqualEvenlyCut16Bits(float a, float b, float min, float max)
            => FloatToEvenlyCut16Bits(a, min, max) == FloatToEvenlyCut16Bits(b, min, max);

        public static uint FloatToEvenlyCut32Bits(float value, float min, float max)
            => (uint)Mathf.Floor(Mathf.InverseLerp(min, max, value) * uint.MaxValue);
        public static float EvenCutToFloat(uint value, float min, float max)
            => Mathf.Lerp(min, max, value/(float)uint.MaxValue);
        public static bool EqualEvenlyCut32Bits(float a, float b, float min, float max)
            => FloatToEvenlyCut32Bits(a, min, max) == FloatToEvenlyCut32Bits(b, min, max);

        public static byte UnitVectorTo8BitsAngle(Vector2 unitVector)
            => FloatToEvenlyCut8Bits(Custom.AimFromOneVectorToAnother(Vector2.zero, unitVector), -180, 180);
        public static Vector2 EvenCutToUnitVector(byte vectorAngle)
            => Custom.DegToVec(EvenCutToFloat(vectorAngle, -180, 180));
        public static bool EqualEvenlyCut8Bits(Vector2 u, Vector2 v)
            => UnitVectorTo8BitsAngle(u) == UnitVectorTo8BitsAngle(v);

        public static ushort UnitVectorTo16BitsAngle(Vector2 unitVector)
            => FloatToEvenlyCut16Bits(Custom.AimFromOneVectorToAnother(Vector2.zero, unitVector), -180, 180);
        public static Vector2 EvenCutToUnitVector(ushort vectorAngle)
            => Custom.DegToVec(EvenCutToFloat(vectorAngle, -180, 180));
        public static bool EqualEvenlyCut16Bits(Vector2 u, Vector2 v)
            => UnitVectorTo16BitsAngle(u) == UnitVectorTo16BitsAngle(v);

        public static uint UnitVectorTo32BitsAngle(Vector2 unitVector)
            => FloatToEvenlyCut32Bits(Custom.AimFromOneVectorToAnother(Vector2.zero, unitVector), -180, 180);
        public static Vector2 EvenCutToUnitVector(uint vectorAngle)
            => Custom.DegToVec(EvenCutToFloat(vectorAngle, -180, 180));
        public static bool EqualEvenlyCut32Bits(Vector2 u, Vector2 v)
            => UnitVectorTo32BitsAngle(u) == UnitVectorTo32BitsAngle(v);

        /// <summary>
        /// Estimates small <see cref="Vector2"/> with 2 <see cref="byte"/> and a <see cref="bool"/>.
        /// The normOffset is the target lenght the vector rests. It is substracted from the vector norm on calculation.
        /// Norm can go up to ~14.8 around offset. The angle is an even 8bits split. Inverted determine if the vector is above its usual norm or not.
        /// </summary>
        public static (byte norm, byte angle, bool inverted) Vector2ToByteVector(Vector2 vector, float normOffset = 0)
        {
            bool inverted = vector.magnitude < normOffset;
            vector = vector.normalized * (vector.magnitude - normOffset);
            float tetha = Mathf.Atan2(-vector.y, -vector.x);
            byte angle = (byte)(128 + Mathf.Floor(tetha * 256f/(2*Mathf.PI)));
            byte norm = (byte)Mathf.Min(255, Mathf.Log(vector.magnitude + 1, 2) * 64f);

            return (norm, angle, inverted);
        }
        public static Vector2 ByteVectorVector2(byte norm, byte angle, bool inverted, float normOffset = 0)
        {
            float fullAngle = 2 * Mathf.PI * angle / 256f;
            float fullNorm = Mathf.Pow(2, norm/64f) - 1;
            Vector2 estimatedVector = new(Mathf.Cos(fullAngle), Mathf.Sin(fullAngle));
            if (inverted)
                return -estimatedVector * (normOffset - fullNorm);
            else
                return estimatedVector * (fullNorm + normOffset);
        }
        public static Vector2 ByteVectorVector2((byte norm, byte angle, bool inverted) byteVector, float normOffset = 0)
            => ByteVectorVector2(byteVector.norm, byteVector.angle, byteVector.inverted, normOffset);
        public static bool EqualByteVector(Vector2 u, Vector2 v, float normOffset = 0)
        {
            var (uN, uA, uI) = Vector2ToByteVector(u, normOffset);
            var (vN, vA, vI) = Vector2ToByteVector(v, normOffset);
            return uN == vN && uA == vA && uI == vI;
        }
    }
}
