namespace FixedData
{
    public interface IData<TKey>
    {
        TKey GetKey();

        void ParseData();

        void OnLoadData();
    }
}
