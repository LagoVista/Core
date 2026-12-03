namespace LagoVista.DigitalOcean.API
{
    public interface IDigitalOceanClientFactory
    {
        IDigitalOceanClient Create(IDigitalOceanSettings settings);
    }
}
