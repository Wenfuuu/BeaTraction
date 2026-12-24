using BeaTraction.Application.DTOs.Attractions.Response;
using BeaTraction.Application.Interfaces;
using BeaTraction.Domain.Interfaces;
using MediatR;

namespace BeaTraction.Application.Queries.Attractions;

public class GetAttractionByIdHandler : IRequestHandler<GetAttractionByIdQuery, AttractionDto>
{
    private readonly IAttractionRepository _attractionRepository;
    private readonly IFileStorage _fileStorage;

    public GetAttractionByIdHandler(
        IAttractionRepository attractionRepository,
        IFileStorage fileStorage)
    {
        _attractionRepository = attractionRepository;
        _fileStorage = fileStorage;
    }

    public async Task<AttractionDto> Handle(GetAttractionByIdQuery request, CancellationToken cancellationToken)
    {
        var attraction = await _attractionRepository.GetByIdAsync(request.Id, cancellationToken);
        
        if (attraction == null)
        {
            throw new InvalidOperationException("Attraction not found");
        }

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
