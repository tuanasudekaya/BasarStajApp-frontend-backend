using BasarStajApp.Entity;
using BasarStajApp.DTOs;
using BasarStajApp.Repositories.Interfaces;
using Microsoft.AspNetCore.Mvc;
using NetTopologySuite;
using NetTopologySuite.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BasarStajApp.Controllers
{
    [ApiController]
    [Route("api/[controller]/[action]")]
    public class PointController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public PointController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var points = await _unitOfWork.Repository<Point>().GetAllAsync();
            var readDtos = points.Select(p => new PointReadDto
            {
                Id = p.Id,
                Name = p.Name,
                WKT = p.WKT,
                Type = p.Type
            }).ToList();

            return Ok(new Response
            {
                Success = true,
                Message = "Tüm noktalar listelendi.",
                Data = readDtos
            });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var point = await _unitOfWork.Repository<Point>().GetByIdAsync(id);
            if (point == null)
                return NotFound(new Response { Success = false, Message = "Kayıt bulunamadı." });

            var readDto = new PointReadDto
            {
                Id = point.Id,
                Name = point.Name,
                WKT = point.WKT,
                Type = point.Type
            };

            return Ok(new Response
            {
                Success = true,
                Message = "Kayıt bulundu.",
                Data = readDto
            });
        }

        [HttpPost]
        public async Task<IActionResult> Add([FromBody] PointCreateDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (!IsValidWkt(dto.WKT))
                return BadRequest(new Response { Success = false, Message = "Geçersiz WKT formatı." });

            try
            {
                var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
                var wktReader = new WKTReader(geometryFactory);

                var point = new Point
                {
                    Name = dto.Name,
                    WKT = dto.WKT,
                    Type = dto.Type,
                    Geom = wktReader.Read(dto.WKT)
                };

                await _unitOfWork.Repository<Point>().AddAsync(point);
                await _unitOfWork.CompleteAsync();

                var readDto = new PointReadDto
                {
                    Id = point.Id,
                    Name = point.Name,
                    WKT = point.WKT,
                    Type = point.Type
                };

                return Ok(new Response
                {
                    Success = true,
                    Message = "Kayıt başarıyla eklendi.",
                    Data = readDto
                });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new Response { Success = false, Message = $"Hata: {ex.Message}" });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] PointUpdateDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (!IsValidWkt(dto.WKT))
                return BadRequest(new Response { Success = false, Message = "Geçersiz WKT formatı." });

            var point = await _unitOfWork.Repository<Point>().GetByIdAsync(id);
            if (point == null)
                return NotFound(new Response { Success = false, Message = "Güncellenecek kayıt bulunamadı." });

            var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
            var wktReader = new WKTReader(geometryFactory);

            try
            {
                point.Name = dto.Name;
                point.WKT = dto.WKT;
                point.Type = dto.Type;
                point.Geom = wktReader.Read(dto.WKT);
            }
            catch
            {
                return BadRequest(new Response { Success = false, Message = "Geometri oluşturulamadı." });
            }

            _unitOfWork.Repository<Point>().Update(point);
            await _unitOfWork.CompleteAsync();

            var readDto = new PointReadDto
            {
                Id = point.Id,
                Name = point.Name,
                WKT = point.WKT,
                Type = point.Type
            };

            return Ok(new Response
            {
                Success = true,
                Message = "Kayıt başarıyla güncellendi.",
                Data = readDto
            });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var point = await _unitOfWork.Repository<Point>().GetByIdAsync(id);
            if (point == null)
                return NotFound(new Response { Success = false, Message = "Silinecek kayıt bulunamadı." });

            _unitOfWork.Repository<Point>().Delete(point);
            await _unitOfWork.CompleteAsync();

            return Ok(new Response
            {
                Success = true,
                Message = "Kayıt başarıyla silindi."
            });
        }

        [HttpPost]
        public async Task<IActionResult> AddRange([FromBody] List<PointCreateDto> dtos)
        {
            var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
            var wktReader = new WKTReader(geometryFactory);

            var points = new List<Point>();
            foreach (var dto in dtos)
            {
                if (!IsValidWkt(dto.WKT)) continue;

                try
                {
                    points.Add(new Point
                    {
                        Name = dto.Name,
                        WKT = dto.WKT,
                        Type = dto.Type,
                        Geom = wktReader.Read(dto.WKT)
                    });
                }
                catch
                {
                    continue;
                }
            }

            foreach (var point in points)
                await _unitOfWork.Repository<Point>().AddAsync(point);

            await _unitOfWork.CompleteAsync();

            var readDtos = points.Select(p => new PointReadDto
            {
                Id = p.Id,
                Name = p.Name,
                WKT = p.WKT,
                Type = p.Type
            }).ToList();

            return Ok(new Response
            {
                Success = true,
                Message = $"{points.Count} kayıt başarıyla eklendi.",
                Data = readDtos
            });
        }

        // Tek ve hafif WKT validasyonu
        private bool IsValidWkt(string wkt)
        {
            if (string.IsNullOrWhiteSpace(wkt)) return false;

            wkt = wkt.Trim().ToUpper();
            return wkt.StartsWith("POINT") || wkt.StartsWith("LINESTRING") || wkt.StartsWith("POLYGON");
        }
        [HttpGet]
        public async Task<IActionResult> Search([FromQuery] string? name, [FromQuery] int? id)
        {
            var repo = _unitOfWork.Repository<Point>();
            var query = (await repo.GetAllAsync()).AsQueryable();

            if (!string.IsNullOrWhiteSpace(name))
                query = query.Where(p => p.Name.ToLower().Contains(name.ToLower()));

            if (id.HasValue)
                query = query.Where(p => p.Id == id.Value);

            var results = query.Select(p => new PointReadDto
            {
                Id = p.Id,
                Name = p.Name,
                WKT = p.WKT,
                Type = p.Type
            }).ToList();

            return Ok(new Response
            {
                Success = true,
                Message = $"{results.Count} kayıt bulundu.",
                Data = results
            });
        }

    }
}
