namespace LeviMixer.Infrastructure.Ipc.Wire;

internal sealed record DevicesPayload(EndpointWire[] Inputs, EndpointWire[] Outputs, string AsioSupport);
