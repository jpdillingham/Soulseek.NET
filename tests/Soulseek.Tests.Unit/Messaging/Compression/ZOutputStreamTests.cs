// <copyright file="ZOutputStreamTests.cs" company="JP Dillingham">
//     Copyright (c) JP Dillingham. All rights reserved.
//
//     This program is free software: you can redistribute it and/or modify
//     it under the terms of the GNU General Public License as published by
//     the Free Software Foundation, either version 3 of the License, or
//     (at your option) any later version.
//
//     This program is distributed in the hope that it will be useful,
//     but WITHOUT ANY WARRANTY; without even the implied warranty of
//     MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//     GNU General Public License for more details.
//
//     You should have received a copy of the GNU General Public License
//     along with this program.  If not, see https://www.gnu.org/licenses/.
// </copyright>

namespace Soulseek.Tests.Unit.Messaging.Compression
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Soulseek.Messaging.Compression;
    using Xunit;

    public class ZOutputStreamTests
    {
        // larger than the internal buffer of ZOutputStream (256KiB), so that several passes are needed to write the output
        private const int LargerThanBuffer = 1024 * 1024;

        [Trait("Category", "Decompress")]
        [Theory(DisplayName = "Write stops at the end of the compressed data when there are bytes after it")]
        [InlineData(10, 1)]
        [InlineData(10, 5000)]
        [InlineData(LargerThanBuffer, 1)]
        [InlineData(LargerThanBuffer, 5000)]
        public async Task Write_Stops_At_The_End_Of_The_Compressed_Data(int length, int trailing)
        {
            var data = GetRandomBytes(length);
            var input = Compress(data).Concat(new byte[trailing]).ToArray();

            var output = new MemoryStream();
            var stream = new ZOutputStream(output);

            await RunWithTimeout(() => stream.Write(input, 0, input.Length));

            Assert.Equal(data, output.ToArray());
        }

        [Trait("Category", "Decompress")]
        [Fact(DisplayName = "Write ignores further writes after the end of the compressed data")]
        public async Task Write_Ignores_Further_Writes_After_The_End_Of_The_Compressed_Data()
        {
            var data = GetRandomBytes(1000);
            var input = Compress(data);

            var output = new MemoryStream();
            var stream = new ZOutputStream(output);

            await RunWithTimeout(() => stream.Write(input, 0, input.Length));
            await RunWithTimeout(() => stream.Write(input, 0, input.Length));

            Assert.Equal(data, output.ToArray());
        }

        [Trait("Category", "Decompress")]
        [Fact(DisplayName = "finish stops when there are bytes after the end of the compressed data")]
        public async Task Finish_Stops_When_There_Are_Bytes_After_The_End_Of_The_Compressed_Data()
        {
            var data = GetRandomBytes(1000);
            var input = Compress(data).Concat(new byte[10]).ToArray();

            var output = new MemoryStream();
            var stream = new ZOutputStream(output);

            await RunWithTimeout(() => stream.Write(input, 0, input.Length));
            await RunWithTimeout(() => stream.finish());

            Assert.Equal(data, output.ToArray());
        }

        [Trait("Category", "Decompress")]
        [Theory(DisplayName = "Decompresses everything when there are no bytes after the end of the compressed data")]
        [InlineData(10, 1)]
        [InlineData(10, int.MaxValue)]
        [InlineData(LargerThanBuffer, 2000)]
        [InlineData(LargerThanBuffer, int.MaxValue)]
        public void Decompresses_Everything_When_There_Are_No_Trailing_Bytes(int length, int chunkSize)
        {
            var data = GetRandomBytes(length);
            var input = Compress(data);

            var output = new MemoryStream();
            var stream = new ZOutputStream(output);

            for (int i = 0; i < input.Length; i += Math.Min(chunkSize, input.Length - i))
            {
                stream.Write(input, i, Math.Min(chunkSize, input.Length - i));
            }

            stream.finish();

            Assert.Equal(data, output.ToArray());
        }

        [Trait("Category", "Decompress")]
        [Fact(DisplayName = "finish throws ZStreamException when the compressed data is truncated")]
        public void Finish_Throws_ZStreamException_When_The_Compressed_Data_Is_Truncated()
        {
            var input = Compress(GetRandomBytes(1000));

            var stream = new ZOutputStream(new MemoryStream());

            stream.Write(input, 0, input.Length - 1);

            Assert.Throws<ZStreamException>(() => stream.finish());
        }

        [Trait("Category", "Decompress")]
        [Fact(DisplayName = "Write throws ZStreamException when the checksum is wrong and there are bytes after it")]
        public void Write_Throws_ZStreamException_When_The_Checksum_Is_Wrong_And_There_Are_Trailing_Bytes()
        {
            var input = Compress(GetRandomBytes(1000));
            input[input.Length - 1] ^= 0xFF;
            input = input.Concat(new byte[10]).ToArray();

            var stream = new ZOutputStream(new MemoryStream());

            Assert.Throws<ZStreamException>(() => stream.Write(input, 0, input.Length));
        }

        private static byte[] Compress(byte[] data)
        {
            var output = new MemoryStream();
            var stream = new ZOutputStream(output, zlibConst.Z_DEFAULT_COMPRESSION);

            stream.Write(data, 0, data.Length);
            stream.finish();

            return output.ToArray();
        }

        private static byte[] GetRandomBytes(int length)
        {
            var bytes = new byte[length];
            new Random().NextBytes(bytes);
            return bytes;
        }

        // a regression here is an infinite loop, so run the action in the background and give up after a while
        private static async Task RunWithTimeout(Action action)
        {
            var task = Task.Run(action);
            var completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(5)));

            Assert.True(completed == task, "The operation did not finish within 5 seconds");
            await task;
        }
    }
}
