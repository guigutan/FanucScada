using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static Focas1;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace FanucScada
{
   
    public class MyFunction
    {
        public static string _configPath = Application.StartupPath + @"\Config\FanucScada.config";
            


        #region 新版 文件读写函数(创建、写入、读取)

        public bool CreateFlie(string PathFile)
        {
            bool result = true;

            if (!File.Exists(PathFile))
            {
                try
                {
                    // 创建文件夹
                    string folderPath = Path.GetDirectoryName(PathFile);
                    if (!Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                    }
                    // 创建文件
                    File.Create(PathFile).Close();
                }
                catch (Exception ex)
                {
                    result = false;
                    MessageBox.Show("CreateFlie错误：\r\n" + ex.Message);
                }
            }
            return result;
        }

        public bool WriteFlie(string path, string[] strArr)
        {
            bool result = false;
            try
            {
                FileStream stream = new FileStream(path, FileMode.Create);//fileMode指定是读取还是写入
                StreamWriter writer = new StreamWriter(stream);
                int rows = strArr.Length;
                for (int i = 0; i < rows; i++)
                {
                    if ((i + 1) < rows)
                    {
                        writer.WriteLine(strArr[i]);//写入一行，写完后会自动换行
                    }
                    else
                    {
                        writer.Write(strArr[i]);//写完后不会换行
                    }
                }
                writer.Close();//释放内存
                stream.Close();//释放内存
                result = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("WriteFlie错误：\r\n" + ex.Message + "\r\n" + path);
            }

            return result;
        }

        public string[] ReadFile(string path, int rows)
        {
            string[] myStrArr = new string[rows];
            try
            {
                FileStream stream = new FileStream(path, FileMode.Open);
                StreamReader reader = new StreamReader(stream);
                for (int i = 0; i < rows; i++)
                {
                    myStrArr[i] = reader.ReadLine();
                }
                reader.Close();
                stream.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("ReadFile错误：\r\n" + ex.Message + "\r\n" + path);
            }
            return myStrArr;
        }

        #endregion


        #region 加密解密
        //可逆加密解密
        public string encodeText(string str)
        {
            string htext = "";
            if (str != null)
            {
                for (int i = 0; i < str.Length; i++)
                {
                    htext = htext + (char)(str[i] + 10 - 1 * 2);
                }
            }

            return htext;
        }
        //可逆加密解密
        public string decodeText(string str)
        {
            string dtext = "";
            if (str != null)
            {
                for (int i = 0; i < str.Length; i++)
                {
                    dtext = dtext + (char)(str[i] - 10 + 1 * 2);
                }
            }

            return dtext;
        }

        #endregion

        public void LoadConstr()
        {
            string[] serverArr = ReadFile(_configPath, 4);
            string str1 = serverArr[0];
            string str2 = serverArr[1];
            string str3 = encodeText(serverArr[2]);
            string str4 = serverArr[3];
           
            var connectionString = new MySqlConnectionStringBuilder
            {
                Server = str1,
                Port = 3306,
                UserID = str2,
                Password =str3,
                Database = str4,
                CharacterSet = "utf8mb4", // 解决乱码，支持emoji
                SslMode = MySqlSslMode.None, // 本地测试关闭SSL，生产环境根据实际设置为Required/VerifyCA
                ConnectionTimeout = 30,
                AllowPublicKeyRetrieval = true // 可选：如果遇到公钥检索错误时启用
            }.ToString();

            Common.ConnStr = connectionString;
            //Common.ConnStr = "Server=localhost;Port=3306;User ID=root;Password=Aa111111;Database=db_scadabrother;SSL Mode=None;Allow Public Key Retrieval=True;Character Set=utf8mb4;Connection Timeout=30";
        }
        

        public bool CheckPingIP(string ip)
        {
            Ping pingSender = new Ping();
            PingReply reply = pingSender.Send(ip, 120);
            if (reply.Status == IPStatus.Success)
            {
                return true;
            }
            else
            {
                return false;
            }
        }




        // 新增：Windows API 用于 DLL 加载检查
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FreeLibrary(IntPtr hModule);

        // 新增：强制 DLL 搜索路径
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool SetDllDirectory(string lpPathName);

        // 导入 FOCAS DLL 函数（fwlib32.dll） - 无变更，但添加 ExactSpelling=true 增强兼容
        [DllImport("fwlib32.dll", EntryPoint = "cnc_allclibhndl3", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern short cnc_allclibhndl3(string ipaddress, ushort port, long timeout, ref ushort handle);

        [DllImport("fwlib32.dll", EntryPoint = "cnc_freelibhndl", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern short cnc_freelibhndl(ushort handle);

        [DllImport("fwlib32.dll", EntryPoint = "cnc_rdmacro", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern short cnc_rdmacro(ushort handle, int number, short length, ref ODBM macro);



        // ODBM 结构体：存储宏变量数据（不变）
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct ODBM
        {
            public short datano;  // 变量号
            public short dummy;   // 保留
            public int mcr_val;   // 整数部分（有符号）
            public short dec_val; // 小数位数
        }
        private static class Focas2Api
        {
            // 建立TCP/IP连接
            [DllImport("FWLIB32.dll", EntryPoint = "cnc_allclibhndl3", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.StdCall)]
            public static extern short CncAllcLibHndl3(
                string ipAddress,
                short port,
                int timeout,
                out ushort handle);

            // 释放连接
            [DllImport("FWLIB32.dll", EntryPoint = "cnc_freelibhndl", CallingConvention = CallingConvention.StdCall)]
            public static extern short CncFreeLibHndl(ushort handle);


        }

        public int GetWkcntrNumFanuc(string ip, int prot)
        {
            int Count = -1;//链接异常

            string dllPath = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "fwlib32.dll");         
            if (!File.Exists(dllPath))            
            {                
                return Count;
            }
            SetDllDirectory(Path.GetDirectoryName(dllPath));  // 强制搜索路径
            IntPtr dllHandle = LoadLibrary(dllPath);
            if (dllHandle == IntPtr.Zero)
            {
                int error = Marshal.GetLastWin32Error();               
                return Count;
            }           
            FreeLibrary(dllHandle);  // 释放预加载
            ushort handle = 0;           
            if (string.IsNullOrEmpty(ip))
            {
                return Count;
            }
            ushort port = (ushort)prot;
            long timeout = 3L;
            short ret = Focas2Api.CncAllcLibHndl3(ip, (short)port, (int)timeout, out handle);
            if (ret != 0)
            {
                // throw new Exception($"连接失败，错误码: {ret}（检查IP/端口）\r\n");
                return Count;
            }
            try
            {
                // 步骤2: 读取 #3901（当前工件计数）
                ODBM macro = new ODBM();
                ret = cnc_rdmacro(handle, 3901, 10, ref macro);
                if (ret == 0)
                {
                    double partCount = macro.mcr_val * Math.Pow(10, -macro.dec_val);
                    Count = (int)partCount;
                }
            }
            catch{ }
            finally
            {
                if (handle != 0)
                {
                    cnc_freelibhndl(handle);
                }
            }
            return Count;
        }






        // FOCAS常量定义
        private const short EW_OK = 0;               // 成功返回值
        private const short PMC_ADDRESS_TYPE_Y = 2;  // PMC输出信号Y类型（需确认机床实际定义）
        private const short DATA_TYPE_BYTE = 0;      // 数据类型：字节
        private const int BUFFER_SIZE = 256;         // PMC数据缓冲区大小

        // PMC数据结构体（对应IODBPMC）
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct IODBPMC
        {
            public short type_a;       // 地址类型（与输入参数一致）
            public short type_d;       // 数据类型（与输入参数一致）
            public short datano_s;     // 起始地址
            public short datano_e;     // 结束地址
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = BUFFER_SIZE)]
            public byte[] data;        // 数据缓冲区（必须与SizeConst长度一致）
        }

        // FOCAS2库函数导入
        private static class Focas2ApiLed
        {
            // 建立TCP/IP连接，获取库句柄
            [DllImport("FWLIB32.dll", EntryPoint = "cnc_allclibhndl3", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.StdCall)]
            public static extern short CncAllcLibHndl3(
                string ipAddress,
                short port,
                int timeout,
                out ushort handle);

            // 释放库句柄
            [DllImport("FWLIB32.dll", EntryPoint = "cnc_freelibhndl", CallingConvention = CallingConvention.StdCall)]
            public static extern short CncFreeLibHndl(ushort handle);

            // 读取PMC地址范围数据
            [DllImport("FWLIB32.dll", EntryPoint = "pmc_rdpmcrng", CallingConvention = CallingConvention.StdCall)]
            public static extern short PmcRdPmcRng(
                ushort handle,
                short adr_type,       // 地址类型（如Y信号为2）
                short data_type,      // 数据类型（字节=0）
                short s_number,       // 起始地址号
                short e_number,       // 结束地址号
                short length,         // 数据长度（计算方式：8 + 数据字节数）
                ref IODBPMC buf);     // 接收数据的结构体
        }
        public int GetLedStatusFanuc(string MachineStype, string ip, int prot)
        {
            //-1异常 1绿 2黄 3红
            int ledStatus = -1;

            string cncIp = ip; 
            short port = (short)prot; 
            int timeout = 3;  

            // 读取的PMC地址范围（可根据需要扩大范围，如从Y0到Y10，即0到10）
            short startAddr = 0;           // 起始地址
            short endAddr = 10;            // 结束地址（读取Y0-Y10，共11个地址）

            ushort handle = 0;
            try
            {              
                short connectResult = Focas2ApiLed.CncAllcLibHndl3(cncIp, port, timeout, out handle);
                if (connectResult != EW_OK)
                {
                    throw new Exception($"连接失败，错误码: {connectResult}（请检查IP和端口）\r\n");
                }
               

                // 2. 初始化PMC数据结构体
                IODBPMC pmcData = new IODBPMC();
                pmcData.data = new byte[BUFFER_SIZE];  // 必须初始化与SizeConst相同长度的数组

                // 3. 计算数据长度（8字节固定头 + 实际数据字节数）
                int dataCount = endAddr - startAddr + 1;  // 读取的地址数量
                short length = (short)(8 + dataCount);     // 总长度 = 8 + 数据字节数

                // 4. 读取PMC数据               
                short readResult = Focas2ApiLed.PmcRdPmcRng(
                    handle,
                    PMC_ADDRESS_TYPE_Y,    // 读取Y输出信号
                    DATA_TYPE_BYTE,        // 字节类型
                    startAddr,
                    endAddr,
                    length,
                    ref pmcData);

                if (readResult != EW_OK)
                {
                    throw new Exception($"读取PMC失败，错误码: {readResult}（请检查地址类型和范围）\r\n");
                }

                if (MachineStype.Contains("Y93Y94Y95"))
                {   
                    //-1异常 1绿 2黄 3红
                    ledStatus = ((pmcData.data[9] & (1 << 4)) != 0 ? 2 : -1);
                    if (ledStatus == -1) { ledStatus = ((pmcData.data[9] & (1 << 5)) != 0 ? 1 : -1); }
                    if (ledStatus == -1) { ledStatus = ((pmcData.data[9] & (1 << 3)) != 0 ? 3 : -1); }
                }
                else  //(MachineStype.Contains("Y47Y50Y51"))
                {
                    //-1异常 1绿 2黄 3红
                    ledStatus = ((pmcData.data[5] & (1 << 1)) != 0 ? 2 : -1);
                    if (ledStatus == -1) { ledStatus = ((pmcData.data[5] & (1 << 0)) != 0 ? 1 : -1); }
                    if (ledStatus == -1) { ledStatus = ((pmcData.data[4] & (1 << 7)) != 0 ? 3 : -1); }
                }
              


               


            }
            catch 
            {               
            }
            finally
            {
                // 6. 释放连接
                if (handle != 0)
                {
                    Focas2Api.CncFreeLibHndl(handle);                   
                }
            }

            return ledStatus;


        }





















        /// <summary>
        /// 获取计数
        /// </summary>
        /// <param name="ip"></param>
        /// <param name="prot"></param>
        /// <returns></returns>
        public int GetWkcntrNum(string ip, int prot)
        {
            int Count = -1;//链接异常
            TcpClient client = new TcpClient();
            client.SendTimeout = client.ReceiveTimeout = 2000;
            try
            {
                IPEndPoint remoteEP = new IPEndPoint(IPAddress.Parse(ip), prot);
                client.SendTimeout = client.ReceiveTimeout = 2000;
                client.Connect(remoteEP);
                if (client.Connected)
                {
                    var networkStream = client.GetStream();
                    var buffer = Encoding.UTF8.GetBytes("%CLOD    WkcntrNum    \r\n00%");
                    networkStream.Write(buffer, 0, buffer.Length);
                    networkStream.ReadTimeout = 3000;
                    var readBuffer = new byte[1024];
                    var len = networkStream.Read(readBuffer, 0, readBuffer.Length);
                    var result = Encoding.UTF8.GetString(readBuffer, 0, len);
                    networkStream.Close(3000);
                    var lines = result.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
                    foreach (var line in lines)
                    {
                        if (line.StartsWith("A01"))
                        {
                            var fields = line.Split(',');
                            Count = Convert.ToInt32(fields[2].Trim());
                            break;
                        }
                    }
                }
                else
                {  
                }
            }
            catch
            {                          
            }
            finally
            {
                if (client.Connected)
                {
                    client.Close();
                }
            }
            return Count;
        }

        public int GetColorStatus(string ip, int prot, string color)
        {
            // -1 通讯错误 1=NO  0=OFF
            int status = -1;           
            TcpClient client = new TcpClient();
            client.SendTimeout = client.ReceiveTimeout = 2000;           
            try
            {
                IPEndPoint remoteEP = new IPEndPoint(IPAddress.Parse(ip), prot);
                client.Connect(remoteEP);
                if (client.Connected)
                {
                    var networkStream = client.GetStream();
                    var buffer = Encoding.UTF8.GetBytes("%CIOCREF " + color + "       \r\n00%");
                    networkStream.Write(buffer, 0, buffer.Length);
                    networkStream.ReadTimeout = 3000;
                    var readBuffer = new byte[1024];
                    var len = networkStream.Read(readBuffer, 0, readBuffer.Length);
                    var result = Encoding.UTF8.GetString(readBuffer, 0, len);
                    networkStream.Close(3000);
                    var lines = result.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
                    int lines_count = lines.Length;                    
                    if (lines_count > 2)
                    {
                        string statusstr = lines[1].Trim();
                        status = statusstr == "ON" ? 1 : 0;
                    }                   
                }
            }
            catch {}
            finally
            {
                if (client.Connected)
                {
                    client.Close();
                }
            }

            return status;
        }


        private int SetLed(int ColorStatus, string ColorStr)
        {  
            //-1 通讯错误 1=NO  0=OFF
            int result = -1;           
            if (ColorStatus == 1&& ColorStr== "GRN")
            {
                result = 1;
            }
            if (ColorStatus == 1 && ColorStr == "YEL")
            {
                result = 2;
            }
            if (ColorStatus == 1 && ColorStr == "RED")
            {
                result = 3;
            }
            return result;

        }

        //获取LED状态 最终存档的
        public int GetLedStatus(string ip, int prot)
        {
            // GetColorStatus：-1 通讯错误 1=NO  0=OFF
            //-1异常 1绿 2黄 3红 4其他
            int result = -99;
            string[]arr=new string[3] { "GRN", "YEL", "RED" }; //绿灯后不再判断 GRN置前  
            for (int i = 0; i < 3; i++)
            {
                int color = GetColorStatus(ip, prot, arr[i]); //-1 通讯错误 1=NO  0=OFF
                if (color != 0)
                {                    
                    result = SetLed(color, arr[i]);
                    break;
                }
            }
            if (result == -99)
            {
                result = 4;
            }

          

            return result;
        }

        //获取正在运行的程序名称（NC程序名称）
        public string GetNcName(string ip, int prot)
        {
            string str = string.Empty;
            TcpClient client = new TcpClient();
            client.SendTimeout = client.ReceiveTimeout = 2000;
            try
            {
                IPEndPoint remoteEP = new IPEndPoint(IPAddress.Parse(ip), prot);
                client.SendTimeout = client.ReceiveTimeout = 2000;
                client.Connect(remoteEP);
                if (client.Connected)
                {
                    var networkStream = client.GetStream();
                    var buffer = Encoding.UTF8.GetBytes("%CREDPRGN          \r\n00%");
                    networkStream.Write(buffer, 0, buffer.Length);
                    networkStream.ReadTimeout = 3000;
                    var readBuffer = new byte[1024];
                    var len = networkStream.Read(readBuffer, 0, readBuffer.Length);
                    var result = Encoding.UTF8.GetString(readBuffer, 0, len);
                    networkStream.Close(3000);
                    var lines = result.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
                    if (lines.Length > 1)
                    {
                        string line2str = lines[1].Trim();
                        if (line2str.Length > 7)
                        {
                            str = "O" + line2str.Substring(4, 4);
                        }
                    }
                }
            }
            catch { }
            finally
            {
                if (client.Connected)
                {
                    client.Close();
                }
            }
            return str;
        }
        //获取正在运行的程序内容（NC程序内容）
        public string GetNcText(string ip, int prot, string NcName)
        {
            string str = string.Empty;
            TcpClient client = new TcpClient();
            client.SendTimeout = client.ReceiveTimeout = 2000;
            try
            {
                IPEndPoint remoteEP = new IPEndPoint(IPAddress.Parse(ip), prot);
                client.SendTimeout = client.ReceiveTimeout = 2000;
                client.Connect(remoteEP);
                if (client.Connected)
                {
                    var networkStream = client.GetStream();
                    var buffer = Encoding.UTF8.GetBytes("%CLOD    " + NcName + "     \r\n00%");
                    networkStream.Write(buffer, 0, buffer.Length);
                    networkStream.ReadTimeout = 3000;
                    var readBuffer = new byte[1024];
                    var len = networkStream.Read(readBuffer, 0, readBuffer.Length);
                    //var result = Encoding.UTF8.GetString(readBuffer, 0, len);
                    var result = Encoding.Default.GetString(readBuffer, 0, len);
                    networkStream.Close(3000);
                    var lines = result.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
                    foreach (var line in lines)
                    {
                        str += line;
                    }
                }
            }
            catch
            {
            }
            finally
            {
                if (client.Connected)
                {
                    client.Close();
                }
            }
            return str;
        }

        public string GetSubstring(string str, string sstr, string estr)
        {
            int subindex1 = str.IndexOf(sstr);//查找第一个字符的位置
            int sublength = 0;
            if (subindex1 != -1) //第一个字符存在
            {
                int subindex2 = str.IndexOf(estr, (subindex1 + (sstr.Length)));//查找第二个字符的位置，需从第一个字符的位置开始查找
                if (subindex2 != -1)
                {
                    sublength = subindex2 - subindex1 - sstr.Length;
                    return str.Substring(subindex1 + sstr.Length, sublength);
                }
                else { return null; }
            }
            else { return null; }
        }







    }
}
