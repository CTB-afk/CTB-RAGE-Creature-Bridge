using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CodeX.Core.Utilities
{


	public static class Lz4Block
	{


		public static byte[] Decompress(byte[] data, int offset, uint outputLength)
		{
			//04 22 4d 18     magic number
			//64 70 b9        3-byte frame descriptor
			//da 82 07 00     block length (492250 bytes here)
			//84 7f 45 4c 46  LZ4-compressed data (ie. tag byte 0x84 followed by

			var magic = BufferUtil.ReadUint(data, offset);
			switch (magic)
			{
				case 0x184d2204://LZ4
					break;
				default:
					break;
			}
			var frameDesc = BufferUtil.ReadUint(data, offset + 4) & 0xFFFFFF;
			switch (frameDesc)
			{
				case 0x00df7040:
				case 0x00824060:
				case 0x00fb5060:
				case 0x00516060:
				case 0x00737060:
					break;
				default:
					break;
			}


			var output = new byte[outputLength];
			var outpos = 0;
			var pos = offset + 7;
			var rem = (int)outputLength;
			while (pos < data.Length)
			{
				var blocklenf = BufferUtil.ReadUint(data, pos);
				var blocklen = blocklenf & 0x7FFFFFFF;
				var blockuncomp = (blocklenf >> 31) > 0;
				pos += 4;
				if (pos + blocklen > data.Length) 
				{ break; }
				if (blocklen == 0) 
				{ break; }//this should be the usual exit case
				if (blockuncomp)
				{
					//this block isn't compressed, just copy the data to the output
					Buffer.BlockCopy(data, pos, output, outpos, (int)blocklen);
					pos += (int)blocklen;
					outpos += (int)blocklen;
					continue;
				}

				var read = 0;
				var blockend = pos + blocklen;
				while (pos < blockend)
				{
					var token = data[pos++];
					var nlits = token >> 4;
					var nexis = token & 0xF;
					if (nlits == 0xF)
					{
						byte xlit = 0xFF;
						while (xlit == 0xFF)
						{
							xlit = data[pos++];
							nlits += xlit;
						}
					}
					//copy literal to output
					Buffer.BlockCopy(data, pos, output, outpos, nlits);
					pos += nlits;
					outpos += nlits;
					read += nlits;

					if (pos >= blockend)
					{ break; }

					var exoffs = BufferUtil.ReadUshort(data, pos);
					pos += 2;
					var expos = outpos - exoffs;
					if (expos < 0)
					{ }
					if (nexis == 0xF)
					{
						byte xexi = 0xFF;
						while (xexi == 0xFF)
						{
							xexi = data[pos++];
							nexis += xexi;
						}
					}
					nexis += 4;
                    //copy existing data to output
                    //Buffer.BlockCopy(output, expos, output, outpos, nexis);
                    for (var i = 0; i < nexis; i++)//can't use block copy here because data could be overlapping
                    {
                        output[outpos + i] = output[expos + i];
                    }
                    outpos += nexis;
					read += nexis;

				}
				if (read == 0) break;

				rem -= read;
				if (pos + 4 > data.Length) 
				{ break; }
			}

			if (pos != data.Length)
			{ }
			if (outpos != outputLength)
			{ }

			return output;
		}


	}

}
