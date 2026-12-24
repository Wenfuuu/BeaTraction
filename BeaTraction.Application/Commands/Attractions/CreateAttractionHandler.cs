using BeaTraction.Application.DTOs.Attractions.Response;
using BeaTraction.Application.Interfaces;
using BeaTraction.Domain.Entities;
using BeaTraction.Domain.Events.Attractions;
using BeaTraction.Domain.Interfaces;
using MediatR;

namespace BeaTraction.Application.Commands.Attractions;

public class CreateAttractionHandler : IRequestHandler<CreateAttractionCommand, AttractionDto>
{
    private readonly IAttractionRepository _attractionRepository;
    private readonly IFileStorage _fileStorage;
    private readonly IPublisher _publisher;

    public CreateAttractionHandler(
        IAttractionRepository attractionRepository, 
        IFileStorage fileStorage,
        IPublisher publisher)
    {
        _attractionRepository = attractionRepository;
        _fileStorage = fileStorage;
        _publisher = publisher;
    }

    public async Task<AttractionDto> Handle(CreateAttractionCommand request, CancellationToken cancellationToken)
    {
        string? imageKey = null;

        await using var stream = request.Image?.OpenReadStream();
        if (stream != null && request.Image?.Length > 0)
        {
            imageKey = await _fileStorage.UploadFileAsync(stream, request.Image.FileName, request.Image.ContentType);
        }

        var attraction = new Attraction
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            ImageKey = imageKey,
            Capacity = request.Capacity,
            CreatedAt = DateTime.UtcNow
        };

        await _attractionRepository.AddAsync(attraction, cancellationToken);

        var domainEvent = new AttractionCreatedEvent(
            attraction.Id,
            attraction.Name,
            attraction.Capacity
        );
        await _publisher.Publish(domainEvent, cancellationToken);

        return new AttractionDto
        {
            Id = attraction.Id,
            Name = attraction.Name,
            Description = attraction.Description,
            ImageUrl = _fileStorage.GetFileUrl(attraction.ImageKey),
            Capacity = attraction.Capacity,
            CreatedAt = attraction.CreatedAt
        };
    }
}
