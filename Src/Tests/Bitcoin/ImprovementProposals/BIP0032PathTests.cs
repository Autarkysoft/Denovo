// Autarkysoft Tests
// Copyright (c) 2020 Autarkysoft
// Distributed under the MIT software license, see the accompanying
// file LICENCE or http://www.opensource.org/licenses/mit-license.php.

using Autarkysoft.Bitcoin.ImprovementProposals;
using System;
using System.Linq;

namespace Tests.Bitcoin.ImprovementProposals
{
    public class BIP0032PathTests
    {
        private const uint Hard = 0x80000000;

        [Fact]
        public void Constructor_FromUIntsTest()
        {
            uint[] uints = { 0x80000000, 1, 0x80000000 + 2, 2 };
            BIP0032Path path = new(uints);
            Assert.Equal(uints, path.Indexes);

            // Create a copy of the array so that changing the original doesn't change the indexes
            Assert.Equal(0x80000000, path.Indexes[0]);
            uints[0] = 0;
            Assert.Equal(0x80000000, path.Indexes[0]);
        }

        [Fact]
        public void Constructor_FromUInts_NullTest()
        {
            BIP0032Path path1 = new(); // parameterless constructor
            BIP0032Path path2 = new((uint[])null!);
            Assert.Empty(path1.Indexes);
            Assert.Empty(path2.Indexes);
        }

        [Theory]
        [InlineData(254, false)]
        [InlineData(255, false)]
        [InlineData(256, true)]
        [InlineData(257, true)]
        public void Constructor_FromUInts_OverflowTest(int count, bool overflow)
        {
            if (overflow)
            {
                Exception ex = Assert.Throws<ArgumentException>(() => new BIP0032Path(new uint[count]));
                Assert.Contains("Too many indexes. Depth cannot exceed 255 (more than 1 byte).", ex.Message);
            }
            else
            {
                BIP0032Path path = new(new uint[count]);
            }
        }


        [Theory]
        [InlineData("m", new uint[0])]
        [InlineData("m ", new uint[0])]
        [InlineData(" m ", new uint[0])]
        [InlineData("m/", new uint[0])]
        [InlineData("m /", new uint[0])]
        [InlineData("m/ ", new uint[0])]
        [InlineData("m/0", new uint[1] { 0 })]
        [InlineData("m/5", new uint[1] { 5 })]
        [InlineData("m/0'", new uint[1] { Hard })]
        [InlineData("m/5'", new uint[1] { Hard + 5 })]
        [InlineData("m/0'/1/2'/43", new uint[4] { Hard, 1, Hard + 2, 43 })]
        // With extra spaces:
        [InlineData("m/8 '/ 1/0 ' /12 ", new uint[4] { Hard + 8, 1, Hard, 12 })]
        // Using 'h' and "H" and "'" to indicate hardened paths:
        [InlineData("m/3h/2H/6'", new uint[3] { Hard + 3, Hard + 2, Hard + 6 })]
        // Empty item at the end (extra /) is ignored
        [InlineData("m/5/", new uint[1] { 5 })]
        // Empty item at the end followed by white-space is ignored
        [InlineData("m/5/6/ ", new uint[2] { 5, 6 })]
        // Upper boundary of non-hardened index
        [InlineData("m/2147483647/ ", new uint[1] { 0x7fff_ffff })]
        // Upper boundary of hardened index
        [InlineData("m/2147483647'/ ", new uint[1] { 0xffff_ffff })]
        public void Constructor_FromStringTest(string toUse, uint[] expected)
        {
            BIP0032Path path = new(toUse);
            Assert.Equal(expected, path.Indexes);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public void Constructor_FromString_NullExceptionTest(string? path)
        {
            Assert.Throws<ArgumentNullException>(() => new BIP0032Path(path!));
        }

        [Theory]
        [InlineData("0'/1/2'/2", "Path should start with letter \"m\".")]
        [InlineData("master/1/2'/2", "Path should start with letter \"m\".")]
        [InlineData("mm/1/2'/2", "Path should start with letter \"m\".")]
        [InlineData("m/1/2'h", "Invalid hardened index indicator.")]
        [InlineData("m/1/1h2", "Invalid hardened index indicator.")]
        [InlineData("m/1/g", "Input (g) is not a valid positive number.")]
        [InlineData("m/1/a", "Input (a) is not a valid positive number.")]
        [InlineData("m/+1/2", "Input (+1) is not a valid positive number.")]
        [InlineData("m/-1/2", "Input (-1) is not a valid positive number.")]
        [InlineData("m/1.0/2", "Input (1.0) is not a valid positive number.")]
        [InlineData("m//1", "Malformed path string containing more than 1 separator per index.")]
        [InlineData("m///1", "Malformed path string containing more than 1 separator per index.")]
        [InlineData("m/1//2", "Malformed path string containing more than 1 separator per index.")]
        [InlineData("m/ /1", "Malformed path string containing more than 1 separator per index.")]
        [InlineData("m/1/-1", "Input (-1) is not a valid positive number.")]
        [InlineData("m/2147483648/2", "Index is too big.")]
        [InlineData("m/2147483648'/2", "Index is too big.")]
        public void Constructor_FromString_FormatExceptionTest(string path, string expErr)
        {
            Exception ex = Assert.Throws<FormatException>(() => new BIP0032Path(path));
            Assert.Contains(expErr, ex.Message);
        }

        [Theory]
        [InlineData(254, false)]
        [InlineData(255, false)]
        [InlineData(256, true)]
        [InlineData(257, true)]
        public void Constructor_FromString_DepthOverflowTest(int count, bool overflow)
        {
            char[] temp = new char[1 + (count * 2)];
            temp[0] = 'm';
            for (int i = 1; i < temp.Length; i += 2)
            {
                temp[i] = '/';
                temp[i + 1] = '1';
            }

            if (overflow)
            {
                Exception ex = Assert.Throws<FormatException>(() => new BIP0032Path(new string(temp)));
                Assert.Contains("Too many indexes. Depth cannot exceed 255 (more than 1 byte).", ex.Message);
            }
            else
            {
                BIP0032Path path = new(new string(temp));
                Assert.Equal(count, path.Indexes.Length);
            }
        }

        [Fact]
        public void Constructor_FromString_MaxDepthWithTrailingSlashTest()
        {
            string pathString = "m/" + string.Join("/", Enumerable.Repeat("1", 255)) + "/";
            BIP0032Path path = new(pathString);
            Assert.Equal(255, path.Indexes.Length);
        }


        [Theory]
        [InlineData(ElectrumMnemonic.MnemonicType.Undefined, new uint[0])]
        [InlineData(ElectrumMnemonic.MnemonicType.Standard, new uint[1] { 0 })]
        [InlineData(ElectrumMnemonic.MnemonicType.SegWit, new uint[2] { Hard, 0 })]
        [InlineData(ElectrumMnemonic.MnemonicType.Legacy2Fa, new uint[2] { 1 + Hard, 0 })]
        [InlineData(ElectrumMnemonic.MnemonicType.SegWit2Fa, new uint[2] { 1 + Hard, 0 })]
        public void Constructor_FromElectrumMnTypeTest(ElectrumMnemonic.MnemonicType mnType, uint[] expected)
        {
            BIP0032Path path = new(mnType);
            Assert.Equal(expected, path.Indexes);
        }

        [Fact]
        public void Constructor_FromElectrumMnType_ExceptionTest()
        {
            ElectrumMnemonic.MnemonicType invalidType = (ElectrumMnemonic.MnemonicType)1000;
            Exception ex = Assert.Throws<ArgumentException>(() => new BIP0032Path(invalidType));
            Assert.Contains("Undefined Electrum mnemonic type.", ex.Message);
        }


        [Theory]
        [InlineData(BIP0032Path.CoinType.Bitcoin, 0 + Hard, false, "m/44'/0'/0'/0")]
        [InlineData(BIP0032Path.CoinType.Bitcoin, 0 + Hard, true, "m/44'/0'/0'/1")]
        [InlineData(BIP0032Path.CoinType.Bitcoin, 1 + Hard, false, "m/44'/0'/1'/0")]
        [InlineData(BIP0032Path.CoinType.Bitcoin, 1 + Hard, true, "m/44'/0'/1'/1")]
        [InlineData(BIP0032Path.CoinType.BitcoinTestnet, 0 + Hard, false, "m/44'/1'/0'/0")]
        [InlineData(BIP0032Path.CoinType.BitcoinTestnet, 0 + Hard, true, "m/44'/1'/0'/1")]
        [InlineData(BIP0032Path.CoinType.BitcoinTestnet, 1 + Hard, false, "m/44'/1'/1'/0")]
        [InlineData(BIP0032Path.CoinType.BitcoinTestnet, 1 + Hard, true, "m/44'/1'/1'/1")]
        [InlineData((BIP0032Path.CoinType)1000, 1 + Hard, true, "m/44'/1000/1'/1")]
        [InlineData((BIP0032Path.CoinType)(1000 + Hard), 1 + Hard, true, "m/44'/1000'/1'/1")]
        public void CreateBip44Test(BIP0032Path.CoinType ct, uint account, bool isChange, string expected)
        {
            BIP0032Path path = BIP0032Path.CreateBip44(ct, account, isChange);
            string actual = path.ToString();
            Assert.Equal(expected, actual);
        }

        [Theory]
        [InlineData(BIP0032Path.CoinType.Bitcoin, 0 + Hard, false, "m/49'/0'/0'/0")]
        [InlineData(BIP0032Path.CoinType.Bitcoin, 0 + Hard, true, "m/49'/0'/0'/1")]
        [InlineData(BIP0032Path.CoinType.Bitcoin, 1 + Hard, false, "m/49'/0'/1'/0")]
        [InlineData(BIP0032Path.CoinType.Bitcoin, 1 + Hard, true, "m/49'/0'/1'/1")]
        [InlineData(BIP0032Path.CoinType.BitcoinTestnet, 0 + Hard, false, "m/49'/1'/0'/0")]
        [InlineData(BIP0032Path.CoinType.BitcoinTestnet, 0 + Hard, true, "m/49'/1'/0'/1")]
        [InlineData(BIP0032Path.CoinType.BitcoinTestnet, 1 + Hard, false, "m/49'/1'/1'/0")]
        [InlineData(BIP0032Path.CoinType.BitcoinTestnet, 1 + Hard, true, "m/49'/1'/1'/1")]
        [InlineData((BIP0032Path.CoinType)1000, 1 + Hard, true, "m/49'/1000/1'/1")]
        [InlineData((BIP0032Path.CoinType)(1000 + Hard), 1 + Hard, true, "m/49'/1000'/1'/1")]
        public void CreateBip49Test(BIP0032Path.CoinType ct, uint account, bool isChange, string expected)
        {
            BIP0032Path path = BIP0032Path.CreateBip49(ct, account, isChange);
            string actual = path.ToString();
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void AddTest()
        {
            BIP0032Path path = new(1, 0x12345678, 3);
            Assert.Equal(new uint[] { 1, 0x12345678, 3 }, path.Indexes);

            path.Add(5);
            Assert.Equal(new uint[] { 1, 0x12345678, 3, 5 }, path.Indexes);

            path.Add(Hard);
            Assert.Equal(new uint[] { 1, 0x12345678, 3, 5, Hard }, path.Indexes);
        }

        [Fact]
        public void Add_ToEmptyTest()
        {
            BIP0032Path path = new();
            path.Add(5);
            Assert.Equal(new uint[] { 5 }, path.Indexes);
        }

        [Theory]
        [InlineData(254, false)]
        [InlineData(255, true)]
        public void Add_OverflowTest(int initialCount, bool overflow)
        {
            BIP0032Path path = new(new uint[initialCount]);
            if (overflow)
            {
                Exception ex = Assert.Throws<ArgumentException>(() => path.Add(5));
                Assert.Contains("Too many indexes. Depth cannot exceed 255 (more than 1 byte).", ex.Message);
            }
            else
            {
                path.Add(5);
                Assert.Equal(initialCount + 1, path.Indexes.Length);
                Assert.Equal(5U, path.Indexes[^1]);
            }
        }

        [Theory]
        [InlineData(new uint[0], "m")]
        [InlineData(new uint[] { 0 }, "m/0")]
        [InlineData(new uint[] { 2 }, "m/2")]
        [InlineData(new uint[] { Hard, 1, Hard + 2, 2 }, "m/0'/1/2'/2")]
        public void ToStringTest(uint[] toUse, string expected)
        {
            BIP0032Path path = new(toUse);
            string actual = path.ToString();
            Assert.Equal(expected, actual);
        }
    }
}
