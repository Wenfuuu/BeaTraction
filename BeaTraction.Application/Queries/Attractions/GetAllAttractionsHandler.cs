using BeaTraction.Application.DTOs.Attractions.Response;
using BeaTraction.Application.Interfaces;
using BeaTraction.Domain.Interfaces;
using MediatR;

namespace BeaTraction.Application.Queries.Attractions;

public class GetAllAttractionsHandler : IRequestHandler<GetAllAttractionsQuery, List<AttractionDto>>
{
    private readonly IAttractionRepository _attractionRepository;
    private readonly IFileStorage _fileStorage;

    public GetAllAttractionsHandler(
        IAttractionRepository attractionRepository,
        IFileStorage fileStorage)
    {
        _attractionRepository = attractionRepository;
        _fileStorage = fileStorage;
    }

    public async Task<List<AttractionDto>> Handle(GetAllAttractionsQuery request, CancellationToken cancellationToken)
    {
        var attractions = await _attractionRepository.GetAllAsync(cancellationToken);

        return attractions.Select(a => new AttractionDto
        {
            Id = a.Id,
            Name = a.Name,
            Description = a.Description,
            ImageUrl = _fileStorage.GetFileUrl(a.ImageKey),
            Capacity = a.Capacity,
            CreatedAt = a.CreatedAt
        }).ToList();
    }
}
