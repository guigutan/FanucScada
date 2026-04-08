using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FanucScada
{
    public partial class Form1 : Form
    {
        MyFunction mf = new MyFunction();        
        SqlFunction sf = new SqlFunction();       
        public static string _ScadaNO;        
        public Form1()
        {
            InitializeComponent();
            mf.LoadConstr();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            button1_Click(null, null);
        }
        private void button1_Click(object sender, EventArgs e)
        {
            button1.Enabled = false;    
            Thread thread = new Thread(ThreadSlc);
            thread.IsBackground = true;
            thread.Start();
        }       

        public List<MyMachine> SlcMachine(string _ScadaNO)
        {           
            List<MyMachine> list = new List<MyMachine>();
            string sql = "select * from t_Machine where MachineStatus=1 order by OrderBy";            
            DataTable dt = sf.slc_of_sql(sql, Common.ConnStr);
            if (dt != null && dt.Rows.Count > 0)
            {
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    MyMachine mm = new MyMachine();
                    //mm.No=((i + 1) / 10).ToString();//分组
                    mm.No = i.ToString(); //不分组
                    mm.MachineID = dt.Rows[i]["MachineID"].ToString();
                    mm.MachineNO = dt.Rows[i]["MachineNO"].ToString();
                    mm.MachineStype = dt.Rows[i]["MachineStype"].ToString();
                    mm.IpAddr = dt.Rows[i]["IpAddr"].ToString();
                    mm.PortNum = dt.Rows[i]["PortNum"].ToString();
                    mm.ScadaNO = _ScadaNO;
                    list.Add(mm);
                }
            }
              
            return list;
        }
        private void ThreadSlc()
        {
            while (true)
            {
                DateTime now = System.DateTime.Now;
                string str1 = now.ToString("yyyyMMddHHmm");               
                if (_ScadaNO != str1)
                {
                    _ScadaNO = str1;
                    List<MyMachine> list = SlcMachine(_ScadaNO);
                    var groups = list.GroupBy(p => p.No);
                    foreach (var group in groups)
                    {                       
                        Thread thread = new Thread(() => ThreadSCADA(group));
                        thread.IsBackground = true;
                        thread.Start();
                    }

                    this.Invoke((Action)(() =>
                    {
                        textBox1.Text = string.Format("每一分钟采集一次，当前正常采集：{0} 共计{1}台", _ScadaNO, list.Count);                       
                    }));

                }
               
            }           
        }

        private void ThreadSCADA(IGrouping<string, MyMachine> group)
        {                       
            string sql = "insert into t_scadadata(MachineID,ScadaNO,WkcntrNum,WkcntrCount,LedStatus,ItemString) values  ";
            foreach (var machine in group)
            {
                bool CkIp = false;
               
                for (int i = 0; i < 3; i++)
                {
                    CkIp = mf.CheckPingIP(machine.IpAddr);
                    if (CkIp)
                    {
                        break;
                    }
                }
                //----------------------
                int WkcntrNum = -1;
                int WkcntrCount = 0;
                int LedStatus = -1;
                string ItemString = "";
                string ScadaNO = machine.ScadaNO;               
                if (CkIp)
                {
                    WkcntrNum = mf.GetWkcntrNumFanuc(machine.IpAddr, Convert.ToInt32(machine.PortNum));
                    WkcntrCount = GetWkcntrCount(WkcntrNum,machine.MachineID, machine.ScadaNO);
                    LedStatus = mf.GetLedStatusFanuc(machine.MachineStype, machine.IpAddr, Convert.ToInt32(machine.PortNum));
                    //string ncName = mf.GetNcName(machine.IpAddr, Convert.ToInt32(machine.PortNum));
                    //string ncText = mf.GetNcText(machine.IpAddr, Convert.ToInt32(machine.PortNum), ncName);
                    //ncText = ncText.Replace("（", "(").Replace("I", "i").Replace("：", ":").Replace("）", ")");
                    //ItemString = mf.GetSubstring(ncText, "(i:", ")");
                }

                sql += string.Format("('{0}','{1}','{2}','{3}','{4}','{5}'),", machine.MachineID, ScadaNO, WkcntrNum, WkcntrCount, LedStatus, ItemString);
            }

            
            sql= sql.Substring(0, sql.Length - 1);

            int count = sf.insert_of_sql(sql,Common.ConnStr);

           // int thisthread = Thread.CurrentThread.ManagedThreadId;
           // MyStr += "线程"+thisthread+":"+count + "\r\n";
           // Thread.CurrentThread.Abort(); 停止会遗漏
        }

        private int GetWkcntrCount(int thisWkcntrNum ,string MachineID, string ScadaNO)
        {
            int result = 0;
            //2023 11 14   17 36
            string year = ScadaNO.Substring(0,4);
            string month = ScadaNO.Substring(4,2);
            string day = ScadaNO.Substring(6,2);
            string hour = ScadaNO.Substring(8,2);
            string minute = ScadaNO.Substring(10,2);
            string lastScadaNO = Convert.ToDateTime(year+"-"+ month+"-"+ day+" "+ hour+":"+ minute+":00").AddMinutes(-1).ToString("yyyyMMddHHmm");

            string sql = "select WkcntrNum from t_scadadata where ";
            sql += string.Format(" MachineID={0} and ScadaNO='{1}'", MachineID, lastScadaNO);

            DataTable dt = sf.slc_of_sql(sql,Common.ConnStr);
            if(dt!=null&&dt.Rows.Count>0)
            {
                int lastWkcntrNum = Convert.ToInt32(dt.Rows[0][0]);
                if (thisWkcntrNum>0&&lastWkcntrNum > 0)
                {
                    int sum = thisWkcntrNum - lastWkcntrNum;
                    if (sum > 0)
                    {
                        result = sum;
                    }
                }
            }

            return result;
        }











        private void 服务器设置SToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ServerSetting ss = new ServerSetting();
            ss.ShowDialog();
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            e.Cancel = true;
        }

        private void 强制退出EToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Environment.Exit(0);
            this.Close();
        }
    }
}




