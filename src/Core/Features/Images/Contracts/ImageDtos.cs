namespace FSNotes.Core.Features.Images.Contracts;

/// <param name="Url">Relative URL to put into markdown, e.g. "/images/{id}".</param>
public sealed record ImageRefDto(Guid Id, string Url);

public sealed record ImageContentDto(Stream Data, string ContentType);
