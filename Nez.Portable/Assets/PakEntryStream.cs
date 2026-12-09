using System;
using System.Buffers;
using System.IO;
using K4os.Compression.LZ4;

namespace Nez
{
	/// <summary>Read-only view of a PAK entry with positions relative to the asset.</summary>
	sealed class PakEntryStream : Stream
	{
		readonly FileStream _file;
		readonly long _offset;
		readonly long _length;
		readonly long[] _blockOffsets;
		long _position;
		byte[] _stored;
		byte[] _decoded;
		int _decodedBlock = -1;
		bool _disposed;

		internal PakEntryStream(FileStream file, long offset, long length, long[] blockOffsets)
		{
			_file = file;
			_offset = offset;
			_length = length;
			_blockOffsets = blockOffsets;
		}

		public override bool CanRead => !_disposed;
		public override bool CanSeek => !_disposed;
		public override bool CanWrite => false;

		public override long Length
		{
			get
			{
				ObjectDisposedException.ThrowIf(_disposed, this);
				return _length;
			}
		}

		public override long Position
		{
			get
			{
				ObjectDisposedException.ThrowIf(_disposed, this);
				return _position;
			}
			set
			{
				ObjectDisposedException.ThrowIf(_disposed, this);
				ArgumentOutOfRangeException.ThrowIfNegative(value);
				_position = value;
			}
		}

		public override int Read(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			return Read(buffer.AsSpan(offset, count));
		}

		public override int ReadByte()
		{
			Span<byte> buffer = stackalloc byte[1];
			return Read(buffer) == 0 ? -1 : buffer[0];
		}

		public override int Read(Span<byte> buffer)
		{
			ObjectDisposedException.ThrowIf(_disposed, this);
			var count = (int)Math.Min(buffer.Length, Math.Max(0, _length - _position));
			if (count == 0)
				return 0;

			if (_blockOffsets == null)
			{
				var offset = _offset + _position;
				if (_file.Position != offset)
					_file.Position = offset;
				_file.ReadExactly(buffer[..count]);
				_position += count;
				return count;
			}

			var remaining = buffer[..count];
			while (!remaining.IsEmpty)
			{
				var block = (int)(_position / ContentPak.BlockSize);
				var withinBlock = (int)(_position % ContentPak.BlockSize);
				var blockLength = (int)Math.Min(_length - (long)block * ContentPak.BlockSize, ContentPak.BlockSize);
				var take = Math.Min(remaining.Length, blockLength - withinBlock);
				if (_decodedBlock == block)
				{
					_decoded.AsSpan(withinBlock, take).CopyTo(remaining);
				}
				else if (take == blockLength)
				{
					ReadBlock(block, remaining[..take]);
				}
				else
				{
					_decodedBlock = -1;
					_decoded ??= ArrayPool<byte>.Shared.Rent(ContentPak.BlockSize);
					ReadBlock(block, _decoded.AsSpan(0, blockLength));
					_decodedBlock = block;
					_decoded.AsSpan(withinBlock, take).CopyTo(remaining);
				}

				_position += take;
				remaining = remaining[take..];
			}

			return count;
		}

		void ReadBlock(int block, Span<byte> output)
		{
			var offset = _blockOffsets[block];
			var storedLength = (int)(_blockOffsets[block + 1] - offset);
			if (_file.Position != offset)
				_file.Position = offset;
			if (storedLength == output.Length)
			{
				_file.ReadExactly(output);
				return;
			}

			_stored ??= ArrayPool<byte>.Shared.Rent(ContentPak.BlockSize);
			var stored = _stored.AsSpan(0, storedLength);
			_file.ReadExactly(stored);
			if (LZ4Codec.Decode(stored, output) != output.Length)
				throw new InvalidDataException($"Invalid LZ4 block {block} at offset {offset} in '{_file.Name}'.");
		}

		public override long Seek(long offset, SeekOrigin origin)
		{
			ObjectDisposedException.ThrowIf(_disposed, this);
			var start = origin switch
			{
				SeekOrigin.Begin => 0,
				SeekOrigin.Current => _position,
				SeekOrigin.End => _length,
				_ => throw new ArgumentOutOfRangeException(nameof(origin))
			};
			if (offset < -start || offset > long.MaxValue - start)
				throw new IOException("Seek is outside the supported range.");

			return _position = start + offset;
		}

		public override void Flush() {}

		public override void SetLength(long value) => throw new NotSupportedException();

		public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

		protected override void Dispose(bool disposing)
		{
			if (disposing && !_disposed)
			{
				_disposed = true;
				if (_stored != null)
				{
					ArrayPool<byte>.Shared.Return(_stored);
					_stored = null;
				}
				if (_decoded != null)
				{
					ArrayPool<byte>.Shared.Return(_decoded);
					_decoded = null;
				}
				_file.Dispose();
			}

			base.Dispose(disposing);
		}
	}
}
