using RepApp.Application.DTOs.Usuario;
using RepApp.Application.Interfaces;
using RepApp.Domain.Entities.Autenticacion;
using RepApp.Domain.ValueObjects;

namespace RepApp.Application.UseCases.Usuario;

public class CrearUsuarioUseCase
{
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IPasswordHashingService _passwordHashingService;

    public CrearUsuarioUseCase(
        IUsuarioRepository usuarioRepository,
        IPasswordHashingService passwordHashingService)
    {
        _usuarioRepository = usuarioRepository;
        _passwordHashingService = passwordHashingService;
    }

    public async Task<UsuarioDto> ExecuteAsync(CrearUsuarioRequest request)
    {
        // Validate required fields
        if (request.Id == Guid.Empty)
        {
            throw new ArgumentException("El ID es requerido", nameof(request.Id));
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new ArgumentException("El email es requerido", nameof(request.Email));
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ArgumentException("La contraseña es requerida", nameof(request.Password));
        }

        if (string.IsNullOrWhiteSpace(request.Nombre))
        {
            throw new ArgumentException("El nombre es requerido", nameof(request.Nombre));
        }

        if (string.IsNullOrWhiteSpace(request.Apellido))
        {
            throw new ArgumentException("El apellido es requerido", nameof(request.Apellido));
        }

        if (request.RolId == Guid.Empty)
        {
            throw new ArgumentException("El rol es requerido", nameof(request.RolId));
        }

        // Create Email value object (validates format)
        var email = Email.Crear(request.Email);

        // Validate email uniqueness
        var existingUsuario = await _usuarioRepository.GetByEmailAsync(email);
        if (existingUsuario != null)
        {
            throw new InvalidOperationException($"Ya existe un usuario con el email {request.Email}");
        }

        // Hash password with bcrypt
        var passwordHash = _passwordHashingService.Hash(request.Password);

        // Create Usuario entity
        var usuario = Domain.Entities.Autenticacion.Usuario.Crear(
            request.Id,
            email,
            passwordHash,
            request.Nombre,
            request.Apellido,
            request.RolId
        );

        // Persist to Security database
        var createdUsuario = await _usuarioRepository.CreateAsync(usuario);

        // Reload to get navigation properties
        var usuarioWithRol = await _usuarioRepository.GetByIdAsync(createdUsuario.Id);

        // Return DTO
        return MapToDto(usuarioWithRol!);
    }

    private UsuarioDto MapToDto(Domain.Entities.Autenticacion.Usuario usuario)
    {
        return new UsuarioDto
        {
            Id = usuario.Id,
            Email = usuario.Email.Value,
            Nombre = usuario.Nombre,
            Apellido = usuario.Apellido,
            Rol = usuario.Rol?.Nombre ?? string.Empty,
            RolId = usuario.RolId,
            Activo = usuario.Activo,
            CreatedAt = usuario.CreatedAt,
            UpdatedAt = usuario.UpdatedAt
        };
    }
}
