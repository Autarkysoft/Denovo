// Autarkysoft Tests
// Copyright (c) 2020 Autarkysoft
// Distributed under the MIT software license, see the accompanying
// file LICENCE or http://www.opensource.org/licenses/mit-license.php.

using Autarkysoft.Bitcoin.Encoders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Tests.Bitcoin.Encoders
{
    public class Base16Tests
    {
        [Theory]
        [InlineData("")]
        [InlineData("0x")]
        [InlineData("01")]
        [InlineData("12abcf")]
        [InlineData("12ABCF")]
        [InlineData("12AbcF")]
        [InlineData("0x12abcf")]
        public void IsValidTest(string hex)
        {
            Assert.True(Base16.IsValid(hex));
        }

        public static IEnumerable<TheoryDataRow<string>> GetInvlidCases()
        {
            yield return null!;
            yield return " ";
            yield return "3";
            yield return "x";
            yield return "g";
            yield return "0g";
            yield return "123";
            yield return "abc";
            yield return "ABC";
            yield return "abcg";
            yield return "0x1";
        }

        [Theory]
        [MemberData(nameof(GetInvlidCases))]
        public void IsValid_FalseTest(string? hex)
        {
            Assert.False(Base16.IsValid(hex!));
        }

        [Theory]
        [InlineData(new byte[] { }, "")]
        [InlineData(new byte[] { }, "0x")]
        [InlineData(new byte[] { 0 }, "00")]
        [InlineData(new byte[] { 0, 0 }, "0000")]
        [InlineData(new byte[] { 16, 42, 255 }, "102aff")]
        [InlineData(new byte[] { 16, 42, 255 }, "0x102aff")]
        [InlineData(new byte[] { 0, 0, 2 }, "000002")]
        // Mixed cases:
        [InlineData(new byte[] { 0xAB, 0xCD }, "ABCD")]
        [InlineData(new byte[] { 0xAB, 0xCD }, "abcd")]
        [InlineData(new byte[] { 0xAB, 0xCD }, "AbCd")]
        [InlineData(new byte[] { 0xAB, 0xCD }, "0xAbCd")]
        public void DecodeTest(byte[] expected, string hex)
        {
            byte[] actual = Base16.Decode(hex);
            Assert.Equal(expected, actual);

            bool b = Base16.TryDecode(hex, out byte[]? result);
            Assert.True(b);
            Assert.Equal(expected, result);
        }

        [Theory]
        [MemberData(nameof(GetInvlidCases))]
        public void Decode_InvlidTest(string? hex)
        {
            Assert.Throws<ArgumentException>(() => Base16.Decode(hex!));

            bool b = Base16.TryDecode(hex!, out byte[]? result);
            Assert.False(b);
            Assert.Null(result);
        }

        [Theory]
        [InlineData(new byte[] { }, "")]
        [InlineData(new byte[] { }, "0x")]
        [InlineData(new byte[] { 0 }, "00")]
        [InlineData(new byte[] { 0, 0 }, "0000")]
        [InlineData(new byte[] { 16, 42, 255 }, "ff2a10")]
        [InlineData(new byte[] { 16, 42, 255 }, "0xff2a10")]
        [InlineData(new byte[] { 0, 0, 2 }, "020000")]
        public void DecodeReverseTest(byte[] expected, string hex)
        {
            byte[] actual = Base16.DecodeReverse(hex);
            Assert.Equal(expected, actual);

            bool b = Base16.TryDecodeReverse(hex, out byte[]? result);
            Assert.True(b);
            Assert.Equal(expected, result);
        }

        [Theory]
        [MemberData(nameof(GetInvlidCases))]
        public void DecodeReverse_InvlidTest(string? hex)
        {
            Assert.Throws<ArgumentException>(() => Base16.DecodeReverse(hex!));

            bool b = Base16.TryDecodeReverse(hex!, out byte[]? result);
            Assert.False(b);
            Assert.Null(result);
        }

        [Theory]
        [InlineData(new byte[] { }, "")]
        [InlineData(new byte[] { 0 }, "00")]
        [InlineData(new byte[] { 0, 0 }, "0000")]
        [InlineData(new byte[] { 16, 42, 255 }, "102aff")]
        [InlineData(new byte[] { 0, 0, 2 }, "000002")]
        public void EncodeTest(byte[] ba, string expected)
        {
            string actual = Base16.Encode(ba);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void AllCharsTest()
        {
            byte[] allHexChars = new byte[256];
            byte[] allHexCharsRev = new byte[256];
            var sb = new StringBuilder(256 * 2);
            var sbRev = new StringBuilder(256 * 2);
            for (int i = 0; i < 256; i++)
            {
                allHexChars[i] = (byte)i;
                allHexCharsRev[i] = (byte)(255 - i);
                sb.Append($"{allHexChars[i]:x2}");
                sbRev.Append($"{allHexCharsRev[i]:x2}");
            }

            string hex = sb.ToString();
            string hexRev = sbRev.ToString();

            string actualHex = Base16.Encode(allHexChars);
            string actualHexRev = Base16.Encode(allHexCharsRev);

            byte[] actualBytes = Base16.Decode(hex);
            byte[] actualBytesRev = Base16.Decode(hexRev);

            Assert.Equal(hex, actualHex);
            Assert.Equal(hexRev, actualHexRev);
            Assert.Equal(allHexChars, actualBytes);
            Assert.Equal(allHexCharsRev, actualBytesRev);

            Assert.Equal(hexRev, Base16.EncodeReverse(allHexChars));
            Assert.Equal(allHexChars, Base16.DecodeReverse(hexRev));
        }

        [Theory]
        [InlineData(new byte[] { }, "")]
        [InlineData(new byte[] { 0 }, "00")]
        [InlineData(new byte[] { 0, 0 }, "0000")]
        [InlineData(new byte[] { 16, 42, 255 }, "ff2a10")]
        [InlineData(new byte[] { 0, 0, 2 }, "020000")]
        public void EncodeReverseTest(byte[] ba, string expected)
        {
            string actual = Base16.EncodeReverse(ba);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Encode_NullTest()
        {
            string actual1 = Base16.Encode(null);
            string actual2 = Base16.Encode(default);
            string actual3 = Base16.EncodeReverse(null);
            string actual4 = Base16.EncodeReverse(default);
            Assert.Equal(string.Empty, actual1);
            Assert.Equal(string.Empty, actual2);
            Assert.Equal(string.Empty, actual3);
            Assert.Equal(string.Empty, actual4);
        }
    }
}
