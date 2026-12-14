using AutoMapper;
using TecnologiaDigitalLK.API.DTOs.Categorias;
using TecnologiaDigitalLK.API.DTOs.Compras;
using TecnologiaDigitalLK.API.DTOs.Gastos;
using TecnologiaDigitalLK.API.DTOs.Productos;
using TecnologiaDigitalLK.API.DTOs.Sucursales;
using TecnologiaDigitalLK.API.DTOs.Traslados;
using TecnologiaDigitalLK.API.DTOs.Usuarios;
using TecnologiaDigitalLK.API.DTOs.Ventas;
using TecnologiaDigitalLK.API.Modelos;

namespace TecnologiaDigitalLK.API.Mapping
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            //USUARIO//

            //Mapeo de UsuarioCreateDto --> Usuario
            CreateMap<UsuarioCreateDto, Usuario>();
            //Mapeo de Usuario --> UsuarioReadDto
            CreateMap<Usuario, UsuarioReadDto>()
                .ForMember(dest => dest.SucursalNombre, opt => opt.MapFrom(src => src.Sucursal != null ? src.Sucursal.Nombre : "Global"));
            //Mapeo de UsuarioUpdate --> Usuario
            CreateMap<UsuarioUpdateDto, Usuario>();


            //CATEGORIA//
            //Mapeo de CategoriaCreateDto --> Categoria
            CreateMap<CategoriaCreateDto, Categoria>();
            //Mapeo de Categoria --> CategoriaReadDto
            CreateMap<Categoria, CategoriaReadDto>();
            //Mapeo de CategoriaUpdateDto --> Categoria
            CreateMap<CategoriaUpdateDto, Categoria>();

            //PRODUCTO
            //Mapeo de ProductoCreateDto --> Producto
            CreateMap<ProductoCreateDto, Producto>()
                .ForMember(dest => dest.ImagenRuta, opt => opt.Ignore());
            //Mapeo de Producto --> ProductoReadDto
            CreateMap<Producto, ProductoReadDto>()
            .ForMember(dest => dest.Stocks,
                opt => opt.MapFrom(src => src.StocksSucursal))
            .ForMember(dest => dest.StockTotal,
                opt => opt.MapFrom(src => src.StocksSucursal != null
                     ? src.StocksSucursal.Sum(s => s.CantidadActual)
                     : 0));
            //Mapeo de ProductoUpdateDto --> Producto
            CreateMap<ProductoUpdateDto, Producto>()
                .ForMember(dest => dest.ImagenRuta, opt => opt.Ignore());


            //SUCURSAL
            //Mapeo de StockSucursal --> StockSucursalReadDto
            CreateMap<StockSucursal, StockSucursalReadDto>();


            //COMPRAS
            //Mapeo CompraCreateDto --> Compra
            CreateMap<CompraCreateDto, Compra>()
                .ForMember(dest => dest.Detalles, opt => opt.Ignore()); // Los detalles se procesan y calculan en el servicio
            //Mapeo DetalleCompraCreateDto --> DetalleCompra
            CreateMap<DetalleCompraCreateDto, DetalleCompra>();
            //Mapeo Compra --> CompraReadDto
            CreateMap<Compra, CompraReadDto>();
            //Mapeo DetalleCompra --> DetalleCompraReadDto
            CreateMap<DetalleCompra, DetalleCompraReadDto>();

            //TRASLADOS
            //Mapeo TrasladoCreateDto -- Traslado
            CreateMap<TrasladosCreateDto, Traslado>()
                 .ForMember(dest => dest.DetallesTraslado, opt => opt.Ignore());
            //Mapeo Traslado --> TrasladosReadDto
            CreateMap<Traslado, TrasladosReadDto>()
                .ForMember(dest => dest.SucursalOrigenNombre, opt => opt.MapFrom(src => src.SucursalOrigen != null ? src.SucursalOrigen.Nombre : string.Empty))
                .ForMember(dest => dest.SucursalDestinoNombre, opt => opt.MapFrom(src => src.SucursalDestino != null ? src.SucursalDestino.Nombre : string.Empty));
            //Mapeo DetalleTrasladoCreateDto --> DetalleTraslado
            CreateMap<DetalleTrasladoCreateDto, DetalleTraslado>();
            //Mapeo DetalleTraslado --> DetalleTrasladoReadDto
            CreateMap<DetalleTraslado, DetalleTrasladoReadDto>();


            //VENTAS
            //Mapeo VentaCreateDto --> Venta
            CreateMap<VentaCreateDto, Venta>()
                .ForMember(dest => dest.DetallesVenta, opt  => opt.Ignore());
            //Mapeo Venta --> VentaReadDto
            CreateMap<Venta, VentaReadDto>()
                .ForMember(dest => dest.MetodoDePagoNombre, opt => opt.MapFrom(src => src.MetodoPago.Nombre));
            //Mapeo DetalleVentaCreateDto --> DetalleVenta
            CreateMap<DetalleVentaCreateDto, DetalleVenta>();
            //Mapeo DetalleVenta --> DetalleVentaReadDto
            CreateMap<DetalleVenta, DetalleVentaReadDto>();

            //GASTOS
            //Mapeo GastoCreateDto --> Gasto
            CreateMap<GastoCreateDto, Gasto>();
            //Mapeo Gasto --> GastoReadDto
            CreateMap<Gasto, GastoReadDto>();
        }
    }
}
