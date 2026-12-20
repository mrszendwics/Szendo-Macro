using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Pipes;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SzendoMacroUI;

internal static class DiscordRichPresence
{
	private const string ClientId = "1570853950817574922";
	private const int OpcodeHandshake = 0;
	private const int OpcodeFrame = 1;
	private const int OpcodeClose = 2;
	private const int OpcodePing = 3;
	private const int OpcodePong = 4;
	private const int MaximumPayloadLength = 1024 * 1024;
	private static readonly object Sync = new object();
	private static CancellationTokenSource? _runCancellation;

	public static void SetEnabled(bool enabled)
	{
		CancellationTokenSource? cancel = null;
		CancellationTokenSource? start = null;
		lock (Sync)
		{
			if (enabled)
			{
				if (_runCancellation != null && !_runCancellation.IsCancellationRequested)
				{
					return;
				}
				start = new CancellationTokenSource();
				_runCancellation = start;
			}
			else
			{
				cancel = _runCancellation;
				_runCancellation = null;
			}
		}

		cancel?.Cancel();
		if (start != null)
		{
			_ = Task.Run(() => RunAndDisposeAsync(start));
		}
	}

	private static async Task RunAndDisposeAsync(CancellationTokenSource source)
	{
		try
		{
			await RunLoopAsync(source.Token).ConfigureAwait(false);
		}
		catch (OperationCanceledException)
		{
		}
		catch
		{
			// Rich Presence must never surface as an unobserved background task error.
		}
		finally
		{
			lock (Sync)
			{
				if (ReferenceEquals(_runCancellation, source))
				{
					_runCancellation = null;
				}
			}
			source.Dispose();
		}
	}

	private static async Task RunLoopAsync(CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			try
			{
				await RunSessionAsync(cancellationToken).ConfigureAwait(false);
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				break;
			}
			catch
			{
				// Discord may be closed or restarting. Retry without interrupting the macro.
			}

			if (!cancellationToken.IsCancellationRequested)
			{
				try
				{
					await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken).ConfigureAwait(false);
				}
				catch (OperationCanceledException)
				{
					break;
				}
			}
		}
	}

	private static async Task RunSessionAsync(CancellationToken cancellationToken)
	{
		NamedPipeClientStream? connectedPipe = await ConnectToDiscordAsync(cancellationToken).ConfigureAwait(false);
		if (connectedPipe == null)
		{
			return;
		}

		using NamedPipeClientStream pipe = connectedPipe;
		await WritePacketAsync(pipe, OpcodeHandshake, JsonSerializer.SerializeToUtf8Bytes(new { v = 1, client_id = ClientId }), cancellationToken).ConfigureAwait(false);
		(int opcode, byte[] payload) = await ReadPacketAsync(pipe, cancellationToken).ConfigureAwait(false);
		if (opcode != OpcodeFrame)
		{
			return;
		}

		await SendActivityAsync(pipe, clear: false, cancellationToken).ConfigureAwait(false);
		try
		{
			while (pipe.IsConnected && !cancellationToken.IsCancellationRequested)
			{
				(int incomingOpcode, byte[] incomingPayload) = await ReadPacketAsync(pipe, cancellationToken).ConfigureAwait(false);
				if (incomingOpcode == OpcodePing)
				{
					await WritePacketAsync(pipe, OpcodePong, incomingPayload, cancellationToken).ConfigureAwait(false);
				}
				else if (incomingOpcode == OpcodeClose)
				{
					return;
				}
			}
		}
		finally
		{
			if (pipe.IsConnected)
			{
				try
				{
					await SendActivityAsync(pipe, clear: true, CancellationToken.None).ConfigureAwait(false);
				}
				catch
				{
				}
			}
		}
	}

	private static async Task<NamedPipeClientStream?> ConnectToDiscordAsync(CancellationToken cancellationToken)
	{
		for (int index = 0; index < 10; index++)
		{
			NamedPipeClientStream candidate = new NamedPipeClientStream(".", "discord-ipc-" + index, PipeDirection.InOut, PipeOptions.Asynchronous);
			try
			{
				await candidate.ConnectAsync(700, cancellationToken).ConfigureAwait(false);
				return candidate;
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				candidate.Dispose();
				throw;
			}
			catch
			{
				candidate.Dispose();
			}
		}
		return null;
	}

	private static Task SendActivityAsync(NamedPipeClientStream pipe, bool clear, CancellationToken cancellationToken)
	{
		object? activity = clear ? null : new { details = "Using Szendo Macro", instance = false };
		byte[] payload = JsonSerializer.SerializeToUtf8Bytes(new
		{
			cmd = "SET_ACTIVITY",
			args = new { pid = Environment.ProcessId, activity },
			nonce = Guid.NewGuid().ToString("N")
		});
		return WritePacketAsync(pipe, OpcodeFrame, payload, cancellationToken);
	}

	private static async Task WritePacketAsync(Stream stream, int opcode, byte[] payload, CancellationToken cancellationToken)
	{
		byte[] header = new byte[8];
		BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(0, 4), opcode);
		BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(4, 4), payload.Length);
		await stream.WriteAsync(header.AsMemory(), cancellationToken).ConfigureAwait(false);
		if (payload.Length > 0)
		{
			await stream.WriteAsync(payload.AsMemory(), cancellationToken).ConfigureAwait(false);
		}
		await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
	}

	private static async Task<(int Opcode, byte[] Payload)> ReadPacketAsync(Stream stream, CancellationToken cancellationToken)
	{
		byte[] header = new byte[8];
		await stream.ReadExactlyAsync(header.AsMemory(), cancellationToken).ConfigureAwait(false);
		int opcode = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(0, 4));
		int payloadLength = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(4, 4));
		if (payloadLength < 0 || payloadLength > MaximumPayloadLength)
		{
			throw new IOException("Discord returned an invalid RPC packet length.");
		}

		byte[] payload = new byte[payloadLength];
		if (payloadLength > 0)
		{
			await stream.ReadExactlyAsync(payload.AsMemory(), cancellationToken).ConfigureAwait(false);
		}
		return (opcode, payload);
	}
}
