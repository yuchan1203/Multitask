using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Progress
{
    public enum AccountCodeError
    {
        None,
        Empty,
        Prefix,
        Decode,
        Checksum,
        Schema,
        Version,
        Bindings
    }

    public static class AccountCodeCodec
    {
        public const string Prefix = "MT6-";
        public const int MaxCodeLength = 1024;

        public static readonly string[] AllowedActionKeys =
        {
            "RightShift", "Space", "LeftShift", "LeftCtrl", "RightCtrl", "Enter", "Tab", "Q", "E", "F"
        };

        private static readonly HashSet<string> AllowedActionKeySet = new(AllowedActionKeys, StringComparer.OrdinalIgnoreCase);

        public static string Encode(PlayerAccountState state)
        {
            PlayerAccountState payload = state ?? PlayerAccountState.CreateDefault();
            payload.EnsureDifficultySlots();
            byte[] jsonBytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            ushort crc = Crc16Ccitt(jsonBytes);
            var framed = new byte[jsonBytes.Length + 2];
            Buffer.BlockCopy(jsonBytes, 0, framed, 0, jsonBytes.Length);
            framed[jsonBytes.Length] = (byte)(crc >> 8);
            framed[jsonBytes.Length + 1] = (byte)crc;
            return Prefix + CrockfordBase32.Encode(framed);
        }

        public static bool TryDecode(string code, out PlayerAccountState state, out AccountCodeError error)
        {
            state = null;
            error = AccountCodeError.None;
            string normalized = Normalize(code);
            if (string.IsNullOrEmpty(normalized))
            {
                error = AccountCodeError.Empty;
                return false;
            }

            if (!normalized.StartsWith(Prefix, StringComparison.Ordinal))
            {
                error = AccountCodeError.Prefix;
                return false;
            }

            string body = normalized.Substring(Prefix.Length);
            if (body.Length == 0 || !CrockfordBase32.TryDecode(body, out byte[] framed) || framed == null || framed.Length < 3)
            {
                error = AccountCodeError.Decode;
                return false;
            }

            int jsonLength = framed.Length - 2;
            var jsonBytes = new byte[jsonLength];
            Buffer.BlockCopy(framed, 0, jsonBytes, 0, jsonLength);
            ushort expected = (ushort)((framed[jsonLength] << 8) | framed[jsonLength + 1]);
            if (Crc16Ccitt(jsonBytes) != expected)
            {
                error = AccountCodeError.Checksum;
                return false;
            }

            string json;
            try
            {
                json = Encoding.UTF8.GetString(jsonBytes);
            }
            catch (ArgumentException)
            {
                error = AccountCodeError.Decode;
                return false;
            }

            PlayerAccountState parsed;
            try
            {
                parsed = JsonUtility.FromJson<PlayerAccountState>(json);
            }
            catch (ArgumentException)
            {
                error = AccountCodeError.Schema;
                return false;
            }

            if (parsed == null)
            {
                error = AccountCodeError.Schema;
                return false;
            }

            if (parsed.v > PlayerAccountState.CurrentSchemaVersion)
            {
                error = AccountCodeError.Version;
                return false;
            }

            if (parsed.v < 1)
            {
                error = AccountCodeError.Schema;
                return false;
            }

            parsed.EnsureDifficultySlots();
            AccountCodeError validation = Validate(parsed);
            if (validation != AccountCodeError.None)
            {
                error = validation;
                return false;
            }

            state = parsed;
            return true;
        }

        public static bool IsAllowedActionKey(string keyName)
        {
            if (string.IsNullOrWhiteSpace(keyName) || !AllowedActionKeySet.Contains(keyName.Trim()))
            {
                return false;
            }

            if (!Enum.TryParse(keyName.Trim(), ignoreCase: true, out Key key))
            {
                return false;
            }

            return key != Key.Digit0 && key != Key.Numpad0;
        }

        public static string FeedbackFor(AccountCodeError error)
        {
            return error switch
            {
                AccountCodeError.None => "코드를 불러왔습니다",
                AccountCodeError.Empty => "코드를 입력하세요",
                AccountCodeError.Prefix => "MT6- 로 시작하는 코드가 필요합니다",
                AccountCodeError.Decode => "코드가 올바르지 않습니다",
                AccountCodeError.Checksum => "코드가 올바르지 않습니다",
                AccountCodeError.Schema => "코드가 올바르지 않습니다",
                AccountCodeError.Version => "새 버전의 코드입니다",
                AccountCodeError.Bindings => "코드의 동작 키를 쓸 수 없습니다",
                _ => "코드가 올바르지 않습니다"
            };
        }

        private static AccountCodeError Validate(PlayerAccountState state)
        {
            if (state.effectsVolume < 0f || state.effectsVolume > 1f)
            {
                return AccountCodeError.Schema;
            }

            if (state.resolutionIndex < 0 || state.resolutionIndex > 2)
            {
                return AccountCodeError.Schema;
            }

            if (!IsAllowedActionKey(state.actionRightShift) || !IsAllowedActionKey(state.actionSpace))
            {
                return AccountCodeError.Bindings;
            }

            if (string.Equals(state.actionRightShift.Trim(), state.actionSpace.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return AccountCodeError.Bindings;
            }

            return AccountCodeError.None;
        }

        private static string Normalize(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(code.Length);
            for (int index = 0; index < code.Length; index++)
            {
                char character = code[index];
                if (char.IsWhiteSpace(character) || character == '-')
                {
                    continue;
                }

                builder.Append(char.ToUpperInvariant(character));
            }

            string compact = builder.ToString();
            if (compact.StartsWith("MT6", StringComparison.Ordinal))
            {
                compact = Prefix + compact.Substring(3);
            }

            return compact;
        }

        private static ushort Crc16Ccitt(byte[] data)
        {
            ushort crc = 0xFFFF;
            for (int index = 0; index < data.Length; index++)
            {
                crc ^= (ushort)(data[index] << 8);
                for (int bit = 0; bit < 8; bit++)
                {
                    if ((crc & 0x8000) != 0)
                    {
                        crc = (ushort)((crc << 1) ^ 0x1021);
                    }
                    else
                    {
                        crc <<= 1;
                    }
                }
            }

            return crc;
        }

        internal static class CrockfordBase32
        {
            private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

            public static string Encode(byte[] data)
            {
                if (data == null || data.Length == 0)
                {
                    return string.Empty;
                }

                int outputLength = (data.Length * 8 + 4) / 5;
                var builder = new StringBuilder(outputLength);
                int buffer = 0;
                int bits = 0;
                for (int index = 0; index < data.Length; index++)
                {
                    buffer = (buffer << 8) | data[index];
                    bits += 8;
                    while (bits >= 5)
                    {
                        bits -= 5;
                        builder.Append(Alphabet[(buffer >> bits) & 31]);
                    }
                }

                if (bits > 0)
                {
                    builder.Append(Alphabet[(buffer << (5 - bits)) & 31]);
                }

                return builder.ToString();
            }

            public static bool TryDecode(string value, out byte[] data)
            {
                data = Array.Empty<byte>();
                if (string.IsNullOrEmpty(value))
                {
                    return false;
                }

                int buffer = 0;
                int bits = 0;
                var bytes = new List<byte>((value.Length * 5) / 8);
                for (int index = 0; index < value.Length; index++)
                {
                    int symbol = DecodeSymbol(value[index]);
                    if (symbol < 0)
                    {
                        return false;
                    }

                    buffer = (buffer << 5) | symbol;
                    bits += 5;
                    if (bits >= 8)
                    {
                        bits -= 8;
                        bytes.Add((byte)((buffer >> bits) & 0xFF));
                    }
                }

                data = bytes.ToArray();
                return data.Length > 0;
            }

            private static int DecodeSymbol(char character)
            {
                switch (character)
                {
                    case 'O':
                        return 0;
                    case 'I':
                    case 'L':
                        return 1;
                    case 'U':
                        return 27;
                    default:
                        int index = Alphabet.IndexOf(character);
                        return index;
                }
            }
        }
    }
}
