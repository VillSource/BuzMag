using Mediator;
using Villsource.BuzMag.MasterData.Contracts.Dtos.NumberSequences;

namespace Villsource.BuzMag.MasterData.Contracts.v1.Admin.Commands;

public sealed record SeedMasterDataDefaultsCommand : ICommand<SeedMasterDataResultDto>;
