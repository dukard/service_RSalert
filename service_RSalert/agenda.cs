using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Data;
using System.Data.SqlClient;
using System.Net;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;

namespace service_RSalert
{
    class agenda
    {
        SqlConnection cnx;
        System.Timers.Timer mytimer = null;
        double intervalo = 60000;
        DataTable dt, aux, aux1,auxiliar, auxiliar1;
        Boolean sindato;
        public String error, cad_JSON, cns = "", error_sender, puntosfinales;
        DateTime hoy;
        int hor, min,lashoras;
        TimeSpan start, end, now;
        System.IO.StreamWriter writearchivo;

        public void Start()
        {
            mytimer = new System.Timers.Timer(intervalo);
            mytimer.AutoReset = true;
            mytimer.Enabled = true;
            mytimer.Start();
            mytimer.Elapsed += new System.Timers.ElapsedEventHandler(mytimer_elapsed);
        }

        private void mytimer_elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            archivo();
        }


        void archivo()
        {
            try
            {
                if (DateTime.Today.DayOfWeek == DayOfWeek.Sunday) return;

                if (DateTime.Today.DayOfWeek == DayOfWeek.Saturday)
                {
                    lashoras = int.Parse(DateTime.Now.ToString("HH"));
                    if ((lashoras < 9) || (lashoras > 13))
                    {
                        return;
                    }
                }
                //==========string ruta = @"C:\Documents and Settings\jorantes.IMPUESTOS\Desktop\log.txt";
                //==========string fecha = DateTime.Now.ToString();
                //==========writearchivo = new System.IO.StreamWriter(ruta, true);
                //==========writearchivo.WriteLine(fecha.ToString() + "\n");
                start = new TimeSpan(9, 0, 0);
                end = new TimeSpan(19, 0, 0);
                now = DateTime.Now.TimeOfDay;

                if (((now > start) && (now < end)))
                {
                    //==========writearchivo.WriteLine("a tiempo\n");
                    String labase, ss, sg, sd, sql,fecha_hoy;

                    fecha_hoy = DateTime.Now.ToString("dd/MM/yyyy");

                    ss = " between 10 and 15 and ss='' and tiempo='at' and status='Nuevo Lead' order by id";
                    sg = " between 60 and 65 and sg='' and tiempo='at' and status='Nuevo Lead' order by id";
                    sd = " between 1439 and 1445 and sd='' and tiempo='at' and status='Nuevo Lead' order by id";
                    //labase = "select id_lead,marca,agencia from rs_status where status='Nuevo Lead' and CAST(hora1 as time) between '09:00:00' and '19:00:00' and DATEDIFF(MINUTE,CAST(hora1 as time),CONVERT(VARCHAR(8), GETDATE(), 108))";
                    //labase = "select id_lead,marca,agencia,tiempo,fecha2,hora2 from rs_status where status='Nuevo Lead' and CAST(hora2 as time) between '09:00:00' and '19:00:00' and DATEDIFF(minute,CONVERT(SmallDateTime,fecha2 + ' ' + hora2, 103),SYSDATETIME())";
                    labase = "select id_lead,marca,agencia,tiempo,fecha2,hora2 from rs_status where DATEDIFF(minute,CONVERT(SmallDateTime,fecha2 + ' ' + hora2, 103),SYSDATETIME())";

                    //send supervisor
                    sql = labase + ss;
                    if (get_dato(sql))
                    {
                        //==========writearchivo.WriteLine("SS\n");
                        auxiliar1 = aux.Copy();
                        destinatarios("ss");
                    }

                    //send gerente general
                    sql = labase + sg;
                    if (get_dato(sql))
                    {
                        //==========writearchivo.WriteLine("SG\n");
                        auxiliar1 = aux.Copy();
                        destinatarios("sg");
                    }

                    //send director
                    sql = labase + sd;
                    if (get_dato(sql))
                    {
                        //==========writearchivo.WriteLine("SD\n");
                        auxiliar1 = aux.Copy();
                        destinatarios("sd");
                    }


                    ////ALERTAS PARA CITAS

                    sql = "select * from rs_status where (status2='Por Confirmar' or status2='Reagendar Cita') and sd2='' and (DATEDIFF(minute,SYSDATETIME(),CONVERT(SmallDateTime,fechacita + ' ' + horacita, 103)) between 10 and 15) order by id";

                    if (get_dato(sql))
                    {
                        auxiliar1 = aux.Copy();
                        destinatarios2("sd");
                    }

                }
                else
                {
                    //==========writearchivo.WriteLine("a des-tiempo\n");
                }

                writearchivo.Close();
            }
            catch (Exception er)
            {
                //==========writearchivo.WriteLine(er.ToString());
                //==========writearchivo.Close();
            }
        }

        private void destinatarios(String nivel)
        {
            int i, j;
            String sql2, loscorreos,lostelefonos,androidtokens,iostokens,elfolio;
            string[] pedazos1, pedazos2;
            StringBuilder builder3 = new StringBuilder();

            try
            {
                for (i = 0; i < auxiliar1.Rows.Count; i++)
                {
                    sql2="";
                    loscorreos = "";
                    lostelefonos = "";
                    androidtokens = "";
                    iostokens = "";
                    elfolio = "";
                    
                    if (nivel == "sd")
                    {
                        sql2 = "select * from Tlogin_rsalert where agencias ='DIRECCION'";
                        if (get_dato(sql2))
                        {   
                            if (aux.Rows[0][5].ToString().Trim() != "") loscorreos = aux.Rows[0][5].ToString();
                            if (aux.Rows[0][6].ToString().Trim() != "") lostelefonos = aux.Rows[0][6].ToString();
                            if (aux.Rows[0][10].ToString().Trim() != "")
                            {
                                if (aux.Rows[0][10].ToString().Trim() == "android")
                                {
                                    androidtokens = aux.Rows[0][11].ToString();
                                }
                                else if (aux.Rows[0][10].ToString().Trim() == "ios")
                                {
                                    iostokens = aux.Rows[0][11].ToString();
                                }
                            }

                            cliente.servicioSoapClient webserv2 = new cliente.servicioSoapClient();
                            webserv2.rsalert_notifications(androidtokens, iostokens);

                            if (loscorreos != "")
                            {
                                loscorreos = loscorreos.Substring(0, (loscorreos.Length - 1));
                                //==========writearchivo.WriteLine("loscorreos: " + loscorreos + "\n");

                                //=================me kede 
                                cliente.servicioSoapClient webserv = new cliente.servicioSoapClient();
                                puntosfinales = webserv.rs_prospecto(auxiliar1.Rows[i][0].ToString());
                                pedazos1 = Regex.Split(puntosfinales, "\\%\\&");
                                builder3.Clear();
                                builder3.Append("<br><br><center>");
                                builder3.Append("<table cellpadding='5' cellspacing='0' border='0'>");
                                builder3.Append("<tr><td colspan='2' style='font-size:15px;background-color:#0C7FA8;color:#FFFFFF'>DATOS DEL LEAD:</td></tr>");
                                builder3.Append("<tr><td bgcolor='#145114' align='right' style='font-family: Arial; font-weight: bold; color: #FFFFFF' width='300'>Llegó:</td><td bgcolor='#00c921' align='left' style='font-family: Arial; color: #dceddf'  width='300'>" + auxiliar1.Rows[i][4] + " - " + auxiliar1.Rows[i][5] + "</td></tr>");
                                builder3.Append("<tr><td bgcolor='#145114' align='right' style='font-family: Arial; font-weight: bold; color: #FFFFFF' width='300'>Se Envió:</td><td bgcolor='#00c921' align='left' style='font-family: Arial; color: #dceddf'  width='300'>" + DateTime.Now.ToString("dd/MM/yyyy") + " - " + DateTime.Now.ToString("HH:mm:ss") + "</td></tr>");

                                for (j = 0; j < pedazos1.Length; j++)
                                {
                                    pedazos2 = Regex.Split(pedazos1[j], "\\#\\+");
                                    if (j == 0) elfolio = pedazos2[1];
                                    builder3.Append("<tr><td bgcolor='#145114' align='right' style='font-family: Arial; font-weight: bold; color: #FFFFFF' width='300'>" + pedazos2[0] + "</td>");
                                    if (pedazos2.Length > 1) builder3.Append("<td bgcolor='#00c921' align='left' style='font-family: Arial; color: #dceddf'  width='300'>" + pedazos2[1] + "</td></tr>");
                                    else builder3.Append("<td bgcolor='#00c921' align='left' style='font-family: Arial; color: #dceddf'  width='300'></td></tr>");
                                }

                                builder3.Append("</table><br>");
                                data("update", "", nivel + "='si'", "rs_status", "id_lead= " + auxiliar1.Rows[i][0]);
                                //==============me kede

                                if (sender("caronemsg@carone.com.mx", loscorreos, "", "caronesite@gmail.com", "Se Alarmó lead=" + auxiliar1.Rows[i][0] + " tiempo= " + auxiliar1.Rows[i][3], "", builder3.ToString(), "ansinaes"))
                                {
                                    //data("update", "", nivel + "='si'", "rs_status", "id_lead= " + auxiliar1.Rows[i][0]);
                                    //==========writearchivo.WriteLine("update: si\n");
                                }
                                else
                                {
                                    //data("update", "", nivel + "='no'", "rs_status", "id_lead=" + auxiliar1.Rows[i][0]);
                                    //==========writearchivo.WriteLine("update: no\n");
                                }
                                                                
                                /*cliente2.WebServiceSoapClient servicioweb = new cliente2.WebServiceSoapClient();
                                servicioweb.make_png(auxiliar1.Rows[i][0].ToString(), builder3.ToString(), elfolio, lostelefonos);*/
                            }
                        }  //end get_dato
                    }
                    else
                    {
                        sql2 = "select * from Tlogin_rsalert where nivel='" + nivel.ToUpper() + "' and agencias like '%" + auxiliar1.Rows[i][1] + "-" + auxiliar1.Rows[i][2] + "%' or agencias='CORPORATIVO'";
                        if (get_dato(sql2))
                        {
                            //obtener datos del lead
                            //==========writearchivo.WriteLine("destinatario: " + nivel + "\n");
                            loscorreos = "";
                            lostelefonos = "";
                            androidtokens = "";
                            iostokens = "";
                            elfolio = "";

                            for (j = 0; j < aux.Rows.Count; j++)
                            {
                                if (aux.Rows[j][5].ToString().Trim() != "") loscorreos += aux.Rows[j][5].ToString() + ",";
                                if (aux.Rows[j][6].ToString().Trim() != "") lostelefonos += aux.Rows[j][6].ToString() + ",";

                                if (aux.Rows[j][10].ToString().Trim() != "")
                                {
                                    if (aux.Rows[j][10].ToString().Trim() == "android")
                                    {
                                        androidtokens += aux.Rows[j][11].ToString() + ",";
                                    }
                                    else if (aux.Rows[j][10].ToString().Trim() == "ios")
                                    {
                                        iostokens += aux.Rows[j][11].ToString() + ",";
                                    }
                                }
                            }

                            if (androidtokens != "") androidtokens = androidtokens.Substring(0, (androidtokens.Length - 1));
                            if (iostokens != "") iostokens = iostokens.Substring(0, (iostokens.Length - 1));

                            cliente.servicioSoapClient webserv2 = new cliente.servicioSoapClient();
                            webserv2.rsalert_notifications(androidtokens,iostokens);

                            if (loscorreos != "")
                            {
                                loscorreos = loscorreos.Substring(0, (loscorreos.Length - 1));
                                //==========writearchivo.WriteLine("loscorreos: " + loscorreos + "\n");

                                //=================me kede 
                                cliente.servicioSoapClient webserv = new cliente.servicioSoapClient();
                                puntosfinales = webserv.rs_prospecto(auxiliar1.Rows[i][0].ToString());
                                pedazos1 = Regex.Split(puntosfinales, "\\%\\&");
                                builder3.Clear();
                                builder3.Append("<br><br><center>");
                                builder3.Append("<table cellpadding='5' cellspacing='0' border='0'>");
                                builder3.Append("<tr><td colspan='2' style='font-size:15px;background-color:#0C7FA8;color:#FFFFFF'>DATOS DEL LEAD:</td></tr>");
                                builder3.Append("<tr><td bgcolor='#145114' align='right' style='font-family: Arial; font-weight: bold; color: #FFFFFF' width='300'>Llegó:</td><td bgcolor='#00c921' align='left' style='font-family: Arial; color: #dceddf'  width='300'>" + auxiliar1.Rows[i][4] + " - " + auxiliar1.Rows[i][5] + "</td></tr>");
                                builder3.Append("<tr><td bgcolor='#145114' align='right' style='font-family: Arial; font-weight: bold; color: #FFFFFF' width='300'>Se Envió:</td><td bgcolor='#00c921' align='left' style='font-family: Arial; color: #dceddf'  width='300'>" + DateTime.Now.ToString("dd/MM/yyyy") + " - " + DateTime.Now.ToString("HH:mm:ss") + "</td></tr>");

                                for (j = 0; j < pedazos1.Length; j++)
                                {
                                    pedazos2 = Regex.Split(pedazos1[j], "\\#\\+");
                                    if (j == 0) elfolio = pedazos2[1];
                                    builder3.Append("<tr><td bgcolor='#145114' align='right' style='font-family: Arial; font-weight: bold; color: #FFFFFF' width='300'>" + pedazos2[0] + "</td>");
                                    if (pedazos2.Length > 1) builder3.Append("<td bgcolor='#00c921' align='left' style='font-family: Arial; color: #dceddf'  width='300'>" + pedazos2[1] + "</td></tr>");
                                    else builder3.Append("<td bgcolor='#00c921' align='left' style='font-family: Arial; color: #dceddf'  width='300'></td></tr>");
                                }

                                builder3.Append("</table><br>");
                                data("update", "", nivel + "='si'", "rs_status", "id_lead= " + auxiliar1.Rows[i][0]);
                                //==============me kede

                                if (sender("caronemsg@carone.com.mx", loscorreos, "", "caronesite@gmail.com", "Se Alarmó lead=" + auxiliar1.Rows[i][0] + " tiempo= " + auxiliar1.Rows[i][3], "", builder3.ToString(), "ansinaes"))
                                {
                                    //data("update", "", nivel + "='si'", "rs_status", "id_lead= " + auxiliar1.Rows[i][0]);
                                    //==========writearchivo.WriteLine("update: si\n");
                                }
                                else
                                {
                                    //data("update", "", nivel + "='no'", "rs_status", "id_lead=" + auxiliar1.Rows[i][0]);
                                    //==========writearchivo.WriteLine("update: no\n");
                                }

                                /*ThreadStart hilo = new ThreadStart(() => {
                                    cliente2.WebServiceSoapClient servicioweb = new cliente2.WebServiceSoapClient();
                                    servicioweb.make_png(auxiliar1.Rows[i][0].ToString(), builder3.ToString(), elfolio, lostelefonos);
                                });
                                Thread subproceso = new Thread(hilo);
                                subproceso.Start();*/

                                /*cliente2.WebServiceSoapClient servicioweb = new cliente2.WebServiceSoapClient();
                                servicioweb.make_png(auxiliar1.Rows[i][0].ToString(), builder3.ToString(), elfolio, lostelefonos);*/
                            }
                        }  //end get_dato
                    }
                }  //end for
            }
            catch (Exception er)
            {
                //writearchivo.WriteLine(er.ToString());
                //writearchivo.Close();
            }
        }


        private void destinatarios2(String nivel)
        {
            int i, j;
            String sql2, loscorreos, lostelefonos, androidtokens, iostokens, elfolio;
            string[] pedazos1, pedazos2;
            StringBuilder builder3 = new StringBuilder();

            try
            {
                for (i = 0; i < auxiliar1.Rows.Count; i++)
                {
                    if (nivel == "sd")
                    {
                        sql2 = "select * from Tlogin_rsalert where agencias ='DIRECCION'";
                        if (get_dato(sql2))
                        {
                            loscorreos = "";
                            lostelefonos = "";
                            androidtokens = "";
                            iostokens = "";
                            elfolio = "";

                            if (aux.Rows[0][5].ToString().Trim() != "") loscorreos = aux.Rows[0][5].ToString();
                            if (aux.Rows[0][6].ToString().Trim() != "") lostelefonos = aux.Rows[0][6].ToString();
                            if (aux.Rows[0][10].ToString().Trim() != "")
                            {
                                if (aux.Rows[0][10].ToString().Trim() == "android")
                                {
                                    androidtokens = aux.Rows[0][11].ToString();
                                }
                                else if (aux.Rows[0][10].ToString().Trim() == "ios")
                                {
                                    iostokens = aux.Rows[0][11].ToString();
                                }
                            }
                            /*****TODAVIA NO
                            cliente.servicioSoapClient webserv2 = new cliente.servicioSoapClient();
                            webserv2.rsalert_notifications(androidtokens, iostokens);
                            ********/
                            if (loscorreos != "")
                            {
                                loscorreos = loscorreos.Substring(0, (loscorreos.Length - 1));
                                //==========writearchivo.WriteLine("loscorreos: " + loscorreos + "\n");

                                //=================me kede 
                                cliente.servicioSoapClient webserv = new cliente.servicioSoapClient();
                                puntosfinales = webserv.rs_prospecto(auxiliar1.Rows[i][1].ToString());
                                pedazos1 = Regex.Split(puntosfinales, "\\%\\&");
                                builder3.Clear();
                                builder3.Append("<br><br><center>");
                                builder3.Append("<table cellpadding='5' cellspacing='0' border='0'>");
                                builder3.Append("<tr><td colspan='2' style='font-size:15px;background-color:#0C7FA8;color:#FFFFFF'>DATOS DEL LEAD:</td></tr>");
                                builder3.Append("<tr><td bgcolor='#ad2e00' align='right' style='font-family: Arial; font-weight: bold; color: #FFFFFF' width='300'>Llegó:</td><td bgcolor='#ff4500' align='left' style='font-family: Arial; color: #dceddf'  width='300'>" + auxiliar1.Rows[i][8] + " - " + auxiliar1.Rows[i][9] + "</td></tr>");
                                builder3.Append("<tr><td bgcolor='#ad2e00' align='right' style='font-family: Arial; font-weight: bold; color: #FFFFFF' width='300'>Se Envió:</td><td bgcolor='#ff4500' align='left' style='font-family: Arial; color: #dceddf'  width='300'>" + DateTime.Now.ToString("dd/MM/yyyy") + " - " + DateTime.Now.ToString("HH:mm:ss") + "</td></tr>");

                                builder3.Append("<tr><td bgcolor='#ad2e00' align='right' style='font-family: Arial; font-weight: bold; color: #FFFFFF' width='300'>Fecha Cita:</td><td bgcolor='#ff4500' align='left' style='font-family: Arial; color: #dceddf'  width='300'>" + auxiliar1.Rows[i][14] + "</td></tr>");
                                builder3.Append("<tr><td bgcolor='#ad2e00' align='right' style='font-family: Arial; font-weight: bold; color: #FFFFFF' width='300'>Hora Cita:</td><td bgcolor='#ff4500' align='left' style='font-family: Arial; color: #dceddf'  width='300'>" + auxiliar1.Rows[i][15] + "</td></tr>");

                                for (j = 0; j < pedazos1.Length; j++)
                                {
                                    pedazos2 = Regex.Split(pedazos1[j], "\\#\\+");
                                    if (j == 0) elfolio = pedazos2[1];
                                    builder3.Append("<tr><td bgcolor='#ad2e00' align='right' style='font-family: Arial; font-weight: bold; color: #FFFFFF' width='300'>" + pedazos2[0] + "</td>");
                                    if (pedazos2.Length > 1) builder3.Append("<td bgcolor='#ff4500' align='left' style='font-family: Arial; color: #dceddf'  width='300'>" + pedazos2[1] + "</td></tr>");
                                    else builder3.Append("<td bgcolor='#ff4500' align='left' style='font-family: Arial; color: #dceddf'  width='300'></td></tr>");
                                }

                                builder3.Append("</table><br>");
                                data("update", "","sd2='si'", "rs_status", "id_lead= " + auxiliar1.Rows[i][1]);
                                //==============me kede

                                if (sender("caronemsg@carone.com.mx", loscorreos, "", "caronesite@gmail.com", "Se Alarmó cita=" + auxiliar1.Rows[i][1] + " tiempo= " + auxiliar1.Rows[i][13], "", builder3.ToString(), "ansinaes"))
                                {
                                    //
                                }
                                else
                                {
                                    //
                                }

                                /*cliente2.WebServiceSoapClient servicioweb = new cliente2.WebServiceSoapClient();
                                servicioweb.make_png(auxiliar1.Rows[i][1].ToString(), builder3.ToString(), elfolio, lostelefonos);*/
                            }
                        }  //end get_dato
                    }
                }  //end for
            }
            catch (Exception er)
            {
                //writearchivo.WriteLine(er.ToString());
                //writearchivo.Close();
            }
        }


        private bool sender(String from, String to, String cc, String bcc, String subject, String text, String html, String pass)
        {
            try
            {
                int i;
                MailMessage correo1 = new MailMessage();
                SmtpClient smtp1 = new SmtpClient();
                if (from == "") return false;
                else correo1.From = new MailAddress(from);
                if (to == "") return false;
                else
                {
                    string[] para = Regex.Split(to, ",");
                    for (i = 0; i < para.Length; i++)
                    {
                        if (para[i].ToString() != "") correo1.To.Add(para[i]);
                    }
                }
                if (cc != "")
                {
                    string[] copias = Regex.Split(cc, ",");
                    for (i = 0; i < copias.Length; i++)
                    {
                        if (copias[i] != "") correo1.CC.Add(copias[i]);
                    }
                }
                if (bcc != "")
                {
                    string[] hiden_copias = Regex.Split(bcc, ",");
                    for (i = 0; i < hiden_copias.Length; i++)
                    {
                        if (hiden_copias[i] != "") correo1.Bcc.Add(hiden_copias[i]);
                    }
                }
                correo1.Subject = subject;
                AlternateView item = AlternateView.CreateAlternateViewFromString(text, null, "text/plain");
                AlternateView view2 = AlternateView.CreateAlternateViewFromString(html, null, "text/html");
                correo1.Body = "";
                correo1.IsBodyHtml = true;
                correo1.AlternateViews.Add(item);
                correo1.AlternateViews.Add(view2);
                correo1.Priority = MailPriority.Normal;

                smtp1.Host = "192.168.11.97";
                smtp1.Port = 25;

                smtp1.Credentials = new NetworkCredential(from, pass);
                smtp1.Send(correo1);
                correo1 = null;
                smtp1 = null;
                item = null;
                view2 = null;
                return true;
            }
            catch (Exception er)
            {
                error_sender = er.ToString();
                return false;
            }
        }


        public bool data(String cmd, String columnas, String values, String tabla, String where)
        {
            String sql = "";

            if (cmd == "insert") sql = "insert into " + tabla + " values(" + values + ")";
            if (cmd == "update") sql = "update " + tabla + " set " + values;
            if (cmd == "delete") sql = "delete from " + tabla;
            if (where != "") sql += " where " + where;

            if (conexion("mod", sql)) return true;
            else
            {
                return false;
            }
        }

        private Boolean get_dato(String cad)
        {
            try
            {
                if (show_sql(cad))
                {
                    if (dt.Rows.Count < 1)
                    {
                        error = "Sin Datos";
                        dt.Dispose();
                        dt = null;
                        return false;
                    }
                    else
                    {
                        aux = null;
                        aux = dt.Copy();
                        dt.Dispose();
                        dt = null;
                        return true;
                    }
                }
                else
                {
                    dt.Dispose();
                    return false;
                }
            }
            catch (Exception er)
            {
                error = er.ToString();
                return false;
            }
        }

        public bool show_sql(String sql)
        {
            try
            {
                if (conexion("cons", sql))
                {
                    if (dt.Rows.Count < 1)
                    {
                        error = "Sin Datos";
                        dt.Dispose();
                        dt = null;
                        return false;
                    }
                    else
                    {
                        return true;
                    }
                }
                else
                {
                    dt.Dispose();
                    error = null;
                    return false;
                }
            }
            catch (Exception er)
            {
                error = er.ToString();
                return false;
            }
        }

        public bool conexion(String tipo, String sql)
        {
            if (tipo == "cons")
            {
                if (!conectar()) return false;
                try
                {
                    SqlCommand sqlCmd = new SqlCommand(sql, cnx);
                    SqlDataAdapter sqlDa = new SqlDataAdapter(sqlCmd);
                    dt = new DataTable();
                    sqlDa.Fill(dt);
                    cnx.Close();
                    cnx.Dispose();
                    cnx = null;
                    sqlCmd.Dispose();
                    sqlCmd = null;
                    sqlDa.Dispose();
                    sqlDa = null;
                    return true;
                }
                catch (Exception ex)
                {
                    error = ex.ToString();
                    cnx.Close();
                    cnx.Dispose();
                    cnx = null;
                    return false;
                }

            }
            if (tipo == "mod")
            {
                if (!conectar()) return false;
                try
                {
                    SqlCommand cmd;
                    cmd = new SqlCommand(sql, cnx);
                    cmd.ExecuteNonQuery();
                    cnx.Close();
                    cnx = null;
                    cmd.Dispose();
                    cmd = null;
                    return true;
                }
                catch (Exception ex)
                {
                    error = ex.ToString();
                    cnx.Close();
                    cnx = null;
                    return false;
                }
            }
            return false;
        }

        private bool conectar()
        {
            try
            {
                //cns = "Server=IMPUESTOS;Database=dukard_db;User Id=dukard_user; Password=ansinas8;";
                cns = "Data Source=192.168.11.171,1433;Initial Catalog = dukard_db; User ID = dukard_user; Password = ansinas8;";
                cnx = new SqlConnection(cns);
                cnx.Open();
                return (cnx.State == ConnectionState.Open);
            }
            catch (Exception ex)
            {
                error = ex.ToString();
                if (cnx.State == ConnectionState.Open) cnx.Close();
                cnx.Dispose();
                cnx = null;
                return false;
            }
        }







    }
}
