using System;
using System.Security.Cryptography;
using System.Threading;

namespace ClipTyper
{
    public class TypingProfile
    {
        public string Name { get; set; }
        public int BaseDelayMs { get; set; }      // Median delay per character
        public double VarianceSigma { get; set; } // Log-normal distribution dispersion (typically 0.25 - 0.45)
        public int DwellTimeMs { get; set; }      // Key down -> Key up hold duration
        public int SentencePauseMs { get; set; }  // Pause after . ! ?
        public int CommaPauseMs { get; set; }     // Pause after , ; :
        public int NewlinePauseMs { get; set; }   // Pause on Enter / new line
        public int WordPauseMs { get; set; }      // Pause on space bar

        public static TypingProfile Normal()
        {
            return new TypingProfile
            {
                Name = "Human Normal (~60 WPM)",
                BaseDelayMs = 82,
                VarianceSigma = 0.35,
                DwellTimeMs = 45,
                SentencePauseMs = 420,
                CommaPauseMs = 210,
                NewlinePauseMs = 480,
                WordPauseMs = 60
            };
        }

        public static TypingProfile Fast()
        {
            return new TypingProfile
            {
                Name = "Human Fast (~90 WPM)",
                BaseDelayMs = 52,
                VarianceSigma = 0.28,
                DwellTimeMs = 35,
                SentencePauseMs = 260,
                CommaPauseMs = 130,
                NewlinePauseMs = 320,
                WordPauseMs = 35
            };
        }

        public static TypingProfile Slow()
        {
            return new TypingProfile
            {
                Name = "Human Slow (~35 WPM)",
                BaseDelayMs = 145,
                VarianceSigma = 0.42,
                DwellTimeMs = 60,
                SentencePauseMs = 620,
                CommaPauseMs = 320,
                NewlinePauseMs = 700,
                WordPauseMs = 95
            };
        }
    }

    public class TypingProgressEventArgs : EventArgs
    {
        public int CurrentIndex { get; set; }
        public int TotalCharacters { get; set; }
        public char CurrentChar { get; set; }
        public int DelayMs { get; set; }
        public int Percent { get; set; }
    }

    public class TypingCompletedEventArgs : EventArgs
    {
        public bool Cancelled { get; set; }
        public int CharactersSent { get; set; }
        public TimeSpan Elapsed { get; set; }
    }

    public class TypingEngine : IDisposable
    {
        private readonly RNGCryptoServiceProvider _rng = new RNGCryptoServiceProvider();
        private readonly byte[] _rngBuffer = new byte[4];
        private volatile bool _cancelRequested = false;
        private volatile bool _isRunning = false;

        public event EventHandler<TypingProgressEventArgs> ProgressChanged;
        public event EventHandler<TypingCompletedEventArgs> Completed;

        public bool IsRunning
        {
            get { return _isRunning; }
        }

        public void Cancel()
        {
            _cancelRequested = true;
        }

        /// <summary>
        /// Generates a cryptographically secure uniform random double in [0.0, 1.0).
        /// </summary>
        private double NextDouble()
        {
            _rng.GetBytes(_rngBuffer);
            uint randUint = BitConverter.ToUInt32(_rngBuffer, 0);
            return (double)randUint / (1.0 + (double)uint.MaxValue);
        }

        /// <summary>
        /// Generates a random integer in [min, max] inclusive using cryptographic RNG.
        /// </summary>
        private int NextInt(int min, int max)
        {
            if (min >= max) return min;
            return min + (int)Math.Floor(NextDouble() * (max - min + 1));
        }

        /// <summary>
        /// Generates a Box-Muller Gaussian standard normal variate (mean 0, stdDev 1).
        /// </summary>
        private double NextGaussian()
        {
            double u1 = 1.0 - NextDouble();
            double u2 = 1.0 - NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }

        /// <summary>
        /// Computes biologically realistic inter-keystroke interval using log-normal distribution.
        /// </summary>
        private int CalculateKeystrokeDelay(char ch, char prevChar, TypingProfile profile, ref int charsSinceHesitation)
        {
            // Base log-normal delay
            double z = NextGaussian();
            double delay = Math.Exp(Math.Log(profile.BaseDelayMs) + profile.VarianceSigma * z);

            // 1. Shifted keys / uppercase letters require physical finger reach
            if (char.IsUpper(ch) || "!@#$%^&*()_+{}|:\"<>?~".IndexOf(ch) >= 0)
            {
                delay += NextInt(25, 55);
            }

            // 2. Word boundary (Space)
            if (ch == ' ')
            {
                delay += NextInt(profile.WordPauseMs - 15, profile.WordPauseMs + 25);
            }

            // 3. Punctuation pauses
            if (ch == '.' || ch == '!' || ch == '?')
            {
                delay += NextInt(profile.SentencePauseMs - 60, profile.SentencePauseMs + 120);
            }
            else if (ch == ',' || ch == ';' || ch == ':')
            {
                delay += NextInt(profile.CommaPauseMs - 40, profile.CommaPauseMs + 60);
            }
            else if (ch == '\n' || ch == '\r')
            {
                delay += NextInt(profile.NewlinePauseMs - 80, profile.NewlinePauseMs + 140);
            }
            else if (ch == '-' || ch == '(' || ch == ')' || ch == '"' || ch == '\'')
            {
                delay += NextInt(40, 90);
            }

            // 4. Consecutive lowercase digram speedup (fluent bursts)
            if (char.IsLower(ch) && char.IsLower(prevChar))
            {
                delay *= 0.88; // 12% faster for fluent letter pairs
            }

            // 5. Occasional human hesitation / reading micro-pause
            charsSinceHesitation++;
            if (charsSinceHesitation > 18 && (ch == ' ' || ch == ',' || ch == '.'))
            {
                // 8% chance at word/clause boundaries to pause like a human glancing back at source
                if (NextDouble() < 0.12)
                {
                    delay += NextInt(220, 480);
                    charsSinceHesitation = 0;
                }
            }

            // Clamp to safe, sane human boundaries (min 20ms, max 1200ms)
            if (delay < 20) delay = 20;
            if (delay > 1200) delay = 1200;

            return (int)Math.Round(delay);
        }

        /// <summary>
        /// Computes randomized physical key dwell time (duration key is depressed).
        /// </summary>
        private int CalculateDwellTime(TypingProfile profile)
        {
            double z = NextGaussian();
            double dwell = profile.DwellTimeMs + z * 10.0;
            if (dwell < 20) dwell = 20;
            if (dwell > 90) dwell = 90;
            return (int)Math.Round(dwell);
        }

        /// <summary>
        /// Sends the text as realistic human keystrokes asynchronously.
        /// </summary>
        public void SendTextAsync(string text, TypingProfile profile)
        {
            if (_isRunning) return;

            ThreadPool.QueueUserWorkItem(delegate
            {
                ExecuteTyping(text, profile);
            });
        }

        private void ExecuteTyping(string text, TypingProfile profile)
        {
            _isRunning = true;
            _cancelRequested = false;

            DateTime startTime = DateTime.UtcNow;
            int total = text.Length;
            int sent = 0;
            int charsSinceHesitation = 0;
            char prevChar = '\0';
            bool cancelled = false;

            try
            {
                for (int i = 0; i < total; i++)
                {
                    // Check if cancelled via flag or ESC key
                    if (_cancelRequested || (NativeMethods.GetAsyncKeyState(NativeMethods.VK_ESCAPE) & 0x8000) != 0)
                    {
                        cancelled = true;
                        break;
                    }

                    char ch = text[i];

                    // Normalize \r\n to single Return key to avoid double line breaks
                    if (ch == '\r')
                    {
                        if (i + 1 < total && text[i + 1] == '\n')
                        {
                            i++; // Skip \r, handle on \n
                        }
                        ch = '\n';
                    }

                    int dwellMs = CalculateDwellTime(profile);
                    int delayMs = CalculateKeystrokeDelay(ch, prevChar, profile, ref charsSinceHesitation);

                    // Send the character
                    if (ch == '\n')
                    {
                        NativeMethods.SendVirtualKey((ushort)NativeMethods.VK_RETURN, dwellMs);
                    }
                    else if (ch == '\t')
                    {
                        NativeMethods.SendVirtualKey((ushort)NativeMethods.VK_TAB, dwellMs);
                    }
                    else
                    {
                        NativeMethods.SendUnicodeChar(ch, dwellMs);
                    }

                    sent++;
                    prevChar = ch;

                    // Report progress
                    if (ProgressChanged != null)
                    {
                        int pct = (int)((sent / (double)total) * 100);
                        ProgressChanged(this, new TypingProgressEventArgs
                        {
                            CurrentIndex = sent,
                            TotalCharacters = total,
                            CurrentChar = ch,
                            DelayMs = delayMs,
                            Percent = pct
                        });
                    }

                    // Sleep for inter-keystroke interval in small chunks to remain responsive to ESC
                    int remainingDelay = delayMs;
                    while (remainingDelay > 0)
                    {
                        if (_cancelRequested || (NativeMethods.GetAsyncKeyState(NativeMethods.VK_ESCAPE) & 0x8000) != 0)
                        {
                            cancelled = true;
                            break;
                        }
                        int slice = Math.Min(remainingDelay, 15);
                        Thread.Sleep(slice);
                        remainingDelay -= slice;
                    }

                    if (cancelled) break;
                }
            }
            finally
            {
                _isRunning = false;
                TimeSpan elapsed = DateTime.UtcNow - startTime;

                if (Completed != null)
                {
                    Completed(this, new TypingCompletedEventArgs
                    {
                        Cancelled = cancelled,
                        CharactersSent = sent,
                        Elapsed = elapsed
                    });
                }
            }
        }

        public void Dispose()
        {
            if (_rng != null)
            {
                _rng.Dispose();
            }
        }
    }
}
