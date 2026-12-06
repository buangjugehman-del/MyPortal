
using System.Security.Cryptography;
using System.Text;

namespace MyPortal.Services
{
    public class EmailPinService
    {
        private const int PinExpirationMinutes = 5;
        private const int ResendCooldownSeconds = 60;
        private const int MaximumAttempts = 5;

        private readonly Dictionary<string, PinChallenge> _challenges = new();
        private readonly object _lock = new();

        private class PinChallenge
        {
            public byte[] Salt { get; set; } = Array.Empty<byte>();
            public byte[] PinHash { get; set; } = Array.Empty<byte>();
            public DateTime ExpiresAt { get; set; }
            public DateTime LastSentAt { get; set; }
            public int Attempts { get; set; }
        }

        public bool TryGeneratePin(
            string email,
            out string pin,
            out int retryAfterSeconds)
        {
            pin = string.Empty;
            retryAfterSeconds = 0;

            if (string.IsNullOrWhiteSpace(email))
                return false;

            var normalizedEmail = email.Trim().ToUpperInvariant();

            lock (_lock)
            {
                var now = DateTime.UtcNow;

                if (_challenges.TryGetValue(
                    normalizedEmail, out var existing))
                {
                    if (now >= existing.ExpiresAt ||
                        existing.Attempts >= MaximumAttempts)
                    {
                        _challenges.Remove(normalizedEmail);
                    }
                    else if (now < existing.LastSentAt.AddSeconds(
                        ResendCooldownSeconds))
                    {
                        retryAfterSeconds = Math.Max(
                            1,
                            (int)Math.Ceiling(
                                (existing.LastSentAt.AddSeconds(
                                    ResendCooldownSeconds) - now)
                                .TotalSeconds));

                        return false;
                    }
                }

                pin = RandomNumberGenerator
                    .GetInt32(100000, 1000000)
                    .ToString();

                var salt = RandomNumberGenerator.GetBytes(32);

                var pinHash = HMACSHA256.HashData(
                    salt,
                    Encoding.UTF8.GetBytes(pin));

                _challenges[normalizedEmail] = new PinChallenge
                {
                    Salt = salt,
                    PinHash = pinHash,
                    ExpiresAt = now.AddMinutes(PinExpirationMinutes),
                    LastSentAt = now,
                    Attempts = 0
                };

                return true;
            }
        }

        // Check whether an existing PIN is still valid.
        public bool HasActivePin(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            var normalizedEmail = email.Trim().ToUpperInvariant();

            lock (_lock)
            {
                if (!_challenges.TryGetValue(
                    normalizedEmail, out var challenge))
                {
                    return false;
                }

                if (DateTime.UtcNow >= challenge.ExpiresAt ||
                    challenge.Attempts >= MaximumAttempts)
                {
                    _challenges.Remove(normalizedEmail);
                    return false;
                }

                return true;
            }
        }

        // Get the remaining resend cooldown.
        public int GetCooldownSeconds(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return 0;

            var normalizedEmail = email.Trim().ToUpperInvariant();

            lock (_lock)
            {
                if (!_challenges.TryGetValue(
                    normalizedEmail, out var challenge))
                {
                    return 0;
                }

                var now = DateTime.UtcNow;

                if (now >= challenge.ExpiresAt ||
                    challenge.Attempts >= MaximumAttempts)
                {
                    _challenges.Remove(normalizedEmail);
                    return 0;
                }

                var cooldownEndsAt =
                    challenge.LastSentAt.AddSeconds(
                        ResendCooldownSeconds);

                if (now >= cooldownEndsAt)
                    return 0;

                return Math.Max(
                    1,
                    (int)Math.Ceiling(
                        (cooldownEndsAt - now).TotalSeconds));
            }
        }

        public bool VerifyPin(string email, string enteredPin)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(enteredPin))
            {
                return false;
            }

            var normalizedEmail = email.Trim().ToUpperInvariant();

            lock (_lock)
            {
                if (!_challenges.TryGetValue(
                    normalizedEmail, out var challenge))
                {
                    return false;
                }

                if (DateTime.UtcNow >= challenge.ExpiresAt ||
                    challenge.Attempts >= MaximumAttempts)
                {
                    _challenges.Remove(normalizedEmail);
                    return false;
                }

                challenge.Attempts++;

                var enteredHash = HMACSHA256.HashData(
                    challenge.Salt,
                    Encoding.UTF8.GetBytes(enteredPin.Trim()));

                var isValid = CryptographicOperations.FixedTimeEquals(
                    challenge.PinHash,
                    enteredHash);

                if (!isValid &&
                    challenge.Attempts >= MaximumAttempts)
                {
                    _challenges.Remove(normalizedEmail);
                }

                return isValid;
            }
        }

        public void RemovePin(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return;

            var normalizedEmail = email.Trim().ToUpperInvariant();

            lock (_lock)
            {
                _challenges.Remove(normalizedEmail);
            }
        }
    }
}
