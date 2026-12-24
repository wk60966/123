using static System.Math;
namespace Polaris.Atlas;

public static class Gallery
{
    static readonly System.Globalization.CultureInfo ru=System.Globalization.CultureInfo.GetCultureInfo("ru-RU");
    public static readonly Motif[] List =
    [
        new(7,"Время","Орбита секунд",static p=>
        {
            var d=p.Now; var sec=(p.Now.Second+p.Now.Millisecond*.001)*Tau/60; 
            p.E(0,0,83,83,1,.4,1);for(int i=0;i<60;i++)p.Ray(0,0,i*Tau/60,74,i%5==0?83:76,1,1);p.S(d.ToString("HH:mm"),0,-5,33);p.S(d.ToString("ss"),0,26,17,1);p.Spark(82*Sin(sec),-82*Cos(sec),10);
        }),
        new(8,"Время","Механика",static p=>
        {
            var sec=(p.Now.Second+p.Now.Millisecond*.001)*Tau/60; var min=(p.Now.Minute+p.Now.Second/60.0)*Tau/60; var hour=(p.Now.Hour%12+p.Now.Minute/60.0)*Tau/12; 
            for(int i=0;i<12;i++){double u=i*Tau/12;p.S((i==0?12:i).ToString(),81*Sin(u),-81*Cos(u),15);}p.Ray(0,0,hour-PI/2,-8,43,6);p.Ray(0,0,min-PI/2,-8,61,3,1);p.Ray(0,0,sec-PI/2,-12,71,1,2);p.O(0,0,4);
        }),
        new(9,"Время","Бинарные часы",static p=>
        {
            var d=p.Now; 
            var digits=d.ToString("HHmmss");for(int i=0;i<6;i++){double x=(i-2.5)*27;for(int j=0;j<4;j++){bool lit=((digits[i]-48)&(1<<j))!=0;p.O(x,30-j*21,7,i/2%2,lit?1:.14);}p.S(digits[i].ToString(),x,56,14,2);}
        }),
        new(10,"Время","Три кольца",static p=>
        {
            var d=p.Now; var sec=(p.Now.Second+p.Now.Millisecond*.001)*Tau/60; var min=(p.Now.Minute+p.Now.Second/60.0)*Tau/60; var hour=(p.Now.Hour%12+p.Now.Minute/60.0)*Tau/12; 
            double[] hands=[hour,min,sec];for(int i=0;i<3;i++){p.E(0,0,78-i*12,78-i*12,i,.16,6);p.Arc(0,0,78-i*12,-PI/2,hands[i],6,i);}p.S(d.ToString("HH:mm"),0,0,25);
        }),
        new(11,"Время","Месяц в точках",static p=>
        {
            var d=p.Now; 
            int count=DateTime.DaysInMonth(d.Year,d.Month);p.S(d.ToString("MMMM",ru),0,-64,21);for(int i=0;i<count;i++){double x=(i%7-3)*21,y=i/7*21-25;p.O(x,y,7,i+1==d.Day?0:1,i+1<=d.Day?.95:.2);if(i+1==d.Day)p.E(x,y,10,10,2,1,1);}
        }),
        new(12,"Время","Полоса года",static p=>
        {
            var d=p.Now; 
            var first=new DateTime(d.Year,1,1);double v=(d-first).TotalSeconds/(first.AddYears(1)-first).TotalSeconds;p.S(d.Year.ToString(),-87,-19,21);p.S(v.ToString("P1",ru),77,-19,18,1);p.L(-112,10,112,10,7,1,.25);p.L(-112,10,-112+224*v,10,7);p.Spark(-112+224*v,10,7);
        }),
        new(13,"Время","Семь дней",static p=>
        {
            var d=p.Now; 
            int k=((int)d.DayOfWeek+6)%7;string[] week=["Пн","Вт","Ср","Чт","Пт","Сб","Вс"];for(int i=0;i<7;i++){double x=(i-3)*39;p.S(week[i],x,-17,13,1);if(i==k)p.O(x,12,17);p.S(d.AddDays(i-k).Day.ToString(),x,12,18,i==k?3:2);}
        }),
        new(14,"Время","Лента минут",static p=>
        {
            var d=p.Now; 
            for(int i=-4;i<=4;i++){double x=(i-d.Second/60.0)*50;p.S(d.AddMinutes(i).ToString("mm"),x,0,i==0?28:17,i==0?0:1,1-Abs(x)/235);}p.L(-24,22,24,22,2);p.S(d.ToString("HH")+" ч",0,-36,19);
        }),
        new(15,"Время","Смена суток",static p=>
        {
            var d=p.Now; 
            double day=d.TimeOfDay.TotalDays;p.Arc(0,24,95,PI,PI,2,1);p.L(-112,24,112,24,1);p.Spark(-95*Cos(day*PI),24-95*Sin(day*PI),15);p.S(d.ToString("HH:mm"),0,48,22);
        }),
        new(16,"Время","Год на пороге",static p=>
        {
            var d=p.Now; 
            var rem=new DateTime(d.Year+1,1,1)-d;p.S("До "+(d.Year+1)+" года",0,-28,17,1);p.S($"{rem.Days} д   {rem.Hours:00}:{rem.Minutes:00}:{rem.Seconds:00}",0,4,26);p.L(-98,28,98,28,2,1,.25);p.L(-98,28,-98+196*rem.Seconds/60,28,2);
        }),
        new(17,"Время","Космическая фаза",static p=>
        {
            var d=p.Now; 
            double f=((d-new DateTime(2000,1,6,18,14,0)).TotalDays/29.53059)%1;p.O(0,0,53);p.O(47*(1-Cos(f*Tau)),0,52,3,.94);p.S("≈ "+((1-Cos(f*Tau))/2).ToString("P0",ru),0,74,16,1);
        }),
        new(18,"Время","Номер недели",static p=>
        {
            var d=p.Now; 
            int num=System.Globalization.ISOWeek.GetWeekOfYear(d);p.S($"НЕДЕЛЯ  {num:00}",0,-16,23);for(int i=0;i<53;i++)p.L(i*4-104,9,i*4-104,i%4==0?23:17,2,1,i<num?1:.2);
        }),
        new(19,"Время","Рабочий цикл",static p=>
        {
            var d=p.Now; 
            double x=d.TimeOfDay.TotalSeconds%1800;bool focus=x<1500;double left=(focus?1500:1800)-x;p.S(focus?"ФОКУС":"ПАУЗА",0,-16,15,1);p.S(TimeSpan.FromSeconds(Ceiling(left)).ToString(@"mm\:ss"),0,10,30);p.Arc(0,0,68,-PI/2,Tau*left/(focus?1500:300),4,focus?0:1);
        }),
        new(20,"Время","Местный полдень",static p=>
        {
            var a=p.A; var d=p.Now; 
            var r=d.Date.AddHours(12);if(d>=r)r=r.AddDays(1);p.S("До полудня",0,-22,14,1);p.S((r-d).ToString(@"hh\:mm\:ss"),0,12,33);p.Ray(0,-53,a,9,15);p.O(0,-53,6);
        }),
        new(21,"Время","Часовые пояса",static p=>
        {
            var d=p.Now; 
            int j=0;foreach(int off in new[]{0,3,9}){var u=d.ToUniversalTime().AddHours(off);p.S($"UTC+{off}",-53,32*(j-1),15,1);p.S(u.ToString("HH:mm"),40,32*(j-1),23);j++;}
        }),
        new(22,"Время","Словами",static p=>
        {
            var d=p.Now; 
            var nums="полночь час два три четыре пять шесть семь восемь девять десять одиннадцать полдень тринадцать четырнадцать пятнадцать шестнадцать семнадцать восемнадцать девятнадцать двадцать".Split();string h=d.Hour<=20?nums[d.Hour]:"двадцать "+(d.Hour==21?"один":nums[d.Hour-20]);p.S(h.ToUpper(ru),0,-13,22);p.S(d.ToString("mm")+" мин",0,15,18,1);
        }),
        new(23,"Зимний воздух","Кристаллы",static p=>
        {
            var a=p.A; var n=p.N; var t=p.T; 
            for(int i=0;i<n;i++){double f=(t*2+p.R(i))%1,x=p.R(60+i)*370-185+14*Sin(a+i),y=240*f-120;for(int j=0;j<6;j++)p.Ray(x,y,j*PI/3+a*(1+i%2),0,3+p.R(i)*6,1,i%2,Sin(PI*f));}
        }),
        new(24,"Зимний воздух","Восходящие фонарики",static p=>
        {
            var a=p.A; var n=p.N; var t=p.T; 
            for(int i=0;i<n;i++){double f=(p.R(i)+t)%1,y=118-232*f,x=350*p.R(i+22)-175+8*Sin(a+2*i);p.E(x,y,6,9,0,Sin(f*PI));p.O(x,y,17,0,.12*Sin(f*PI));p.L(x-3,y+7,x+3,y+7,2,1,Sin(f*PI));}
        }),
        new(25,"Зимний воздух","Снежная воронка",static p=>
        {
            var a=p.A; var n=p.N; var t=p.T; 
            for(int i=0;i<5*n;i++){double u=(t+i*.061)%1,v=u*Tau*5+a,r=u*94;p.O(r*Cos(v),r*Sin(v),1+2*u,1-i%2,Sin(PI*u));}
        }),
        new(26,"Зимний воздух","Ледяной дождь",static p=>
        {
            var n=p.N; var t=p.T; 
            for(int i=0;i<n*2;i++){double x=p.R(i)*340-170,y=((t*5+p.R(i+160))%1)*212-106;p.L(x,y,x-9,y+20,1+i%2,1,.6);if(y>80)p.E(x-9,105,4+(y-80)*.8,3,0,(106-y)/26,1);}
        }),
        new(27,"Зимний воздух","Тропинки ветра",static p=>
        {
            var a=p.A; 
            for(int i=0;i<4;i++){double k=i*32-56;for(int j=0;j<36;j++){double x=(j-18)*10,u=x/53+a+i;p.L(x,k+Sin(u)*13,x+10,k+Sin(u+10.0/53)*13,1+i%2,i%2,.45+.35*Sin(a*3-j*.17));}}
        }),
        new(28,"Зимний воздух","Замерзающее окно",static p=>
        {
            var a=p.A; var n=p.N; 
            for(int i=0;i<n;i++){double x=i*280.0/n-140,h=(48+109*p.R(i))*(.8+.2*Cos(a+i));p.L(x,79,x+8,79-h,2,1,.8);for(int j=1;j<=4;j++){double y=79-j*h/6;p.L(x+j,y,x+18,y-h/5,1,0,.72);p.L(x+j,y,x-10,y-h/7,1,0,.72);}}
        }),
        new(29,"Зимний воздух","Пушистый сугроб",static p=>
        {
            var a=p.A; var n=p.N; var t=p.T; 
            for(int i=0;i<50;i++){double x=i*7-172;double h=25+12*Cos(x*.04)+8*Sin(x*.061+a);p.L(x,55,x,30-h,8,1,.65);p.O(x,30-h,5,2,.8);}for(int i=0;i<n;i++)p.O(p.R(i)*310-155,((t+p.R(99+i))%1)*84-104,2);
        }),
        new(30,"Зимний воздух","Морозное дыхание",static p=>
        {
            var n=p.N; var t=p.T; 
            for(int i=0;i<n;i++){double u=(t+p.R(i))%1;p.E(235*u-120,32*Sin(u*PI*2+i),14+u*44,10+u*22,1,.095*Sin(u*PI));}
        }),
        new(31,"Зимний воздух","Полярная штора",static p=>
        {
            var a=p.A; 
            for(int i=0;i<82;i++){double x=i*5-205,y=25*Sin(a+x*.018)+17*Cos(a*2-x*.013);p.L(x,y,x+13,y-48-33*Cos(a+i*.14),5,i<40?0:1,.3*Sin(i*PI/82));p.O(x,y,2,2,.3);}
        }),
        new(32,"Зимний воздух","Вьюга в шаре",static p=>
        {
            var a=p.A; var n=p.N; 
            p.E(0,0,89,89,1,.8,2);p.Arc(0,0,78,3.54,.9,5,2,.6);for(int i=0;i<3*n;i++){double v=p.R(i+66)*Tau+a,r=82*Sqrt(p.R(i));p.O(Cos(v)*r,Sin(v)*r,1+p.R(i)*2,i%2);}p.L(-57,88,57,88,12);
        }),
        new(33,"Зимний воздух","Зимняя радуга",static p=>
        {
            var a=p.A; 
            for(int i=0;i<6;i++)p.Arc(0,55,123-i*7,PI+.06,PI-.12,4,i%3,.28+.24*Sin(a+i*.56));
        }),
        new(34,"Зимний воздух","Солнечные лучи",static p=>
        {
            var a=p.A; var n=p.N; 
            for(int i=0;i<n;i++){double u=p.R(i)*.97+.54+.04*Sin(a+i);p.Ray(-82,-95,u,6,105+100*p.R(i+50),6+13*p.R(i),0,.05+.045*Cos(a+i));}p.Spark(-82,-95,19);
        }),
        new(35,"Зимний воздух","Капли на стекле",static p=>
        {
            var n=p.N; var t=p.T; 
            for(int i=0;i<n;i++){double x=p.R(i)*308-154,y=200*((p.R(i+42)+t*t*(3-2*t))%1)-100,r=3+p.R(i+12)*7;p.E(x,y,r,1.4*r,1,.4,1);p.O(x-r*.4,y-r*.6,1.6,2,.9);p.L(x,y-r,x,y-3*r,1,1,.2);}
        }),
        new(36,"Зимний воздух","Горный туман",static p=>
        {
            var a=p.A; 
            for(int j=0;j<3;j++)for(int i=0;i<12;i++){double u=Tau*i/12+a+j;p.E(133*Sin(u),31*j+13*Cos(3*u)-30,55,22,1-j%2,.05);}
        }),
        new(37,"Зимний воздух","Снежный хвост",static p=>
        {
            var a=p.A; var n=p.N; 
            for(int i=0;i<n*2;i++){double u=a-i*.045;p.O(134*Cos(u),62*Sin(u*2),4-i*1.6/n,i%2,1-i/(2.0*n));}p.Spark(134*Cos(a),62*Sin(2*a),9);
        }),
        new(38,"Зимний воздух","Сосульки",static p=>
        {
            var n=p.N; var t=p.T; 
            for(int i=0;i<n;i++){double x=264.0*i/n-132,h=25+p.R(i)*73,f=(t*3+p.R(i))%1;for(int j=-3;j<=3;j++)p.L(x+2*j,-65,x,-65+h*(1-Abs(j)*.08),2,j<0?0:1,.6);p.E(x,-65+h+f*f*64,2,4,0,1-f);}
        }),
        new(39,"Украшения","Ель со звёздами",static p=>
        {
            var a=p.A; var n=p.N; 
            p.Tree(0,93,170,1);p.Spark(0,-82,15);for(int i=0;i<n;i++){double f=p.R(i);p.O((p.R(i+72)-.5)*f*94,141*f-49,3+i%3,0,.62+.35*Sin(i+a*3));}
        }),
        new(40,"Украшения","Маятник",static p=>
        {
            var a=p.A; 
            double x=57*Sin(a),y=Sqrt(155*155-x*x)-100;p.L(0,-100,x,y,1);p.O(x,y,27,1);p.Arc(x,y,21,3.8,.9,4,2,.8);p.E(x,y,26,26,0,1,2);
        }),
        new(41,"Украшения","Серпантин",static p=>
        {
            var a=p.A; 
            for(int i=0;i<80;i++){double v=a+i*.32;p.L(28*Cos(v),i*2-80,28*Cos(v+.32),i*2-78,5,Sin(v)>0?0:1,.85);}
        }),
        new(42,"Украшения","Бант",static p=>
        {
            var a=p.A; 
            p.E(-29,-4,30,17,0,.88,7);p.E(29,-4,30,17,0,.88,7);p.L(0,0,-38+6*Sin(a),52,11,1);p.L(0,0,36+6*Cos(a),53,11,1);p.O(0,0,14);
        }),
        new(43,"Украшения","Подарок",static p=>
        {
            var a=p.A; 
            for(int i=-42;i<43;i+=6)p.L(i,-25,i,45,7,1);double y=-32-15*Pow(Max(0,Sin(a)),3);p.L(-49,y,49,y,14);p.L(0,-27,0,45,11);p.E(-14,y-14,13,9,0,1,4);p.E(14,y-14,13,9,0,1,4);p.Spark(0,y-18,8);
        }),
        new(44,"Украшения","Свеча",static p=>
        {
            var a=p.A; 
            p.L(0,54,0,-23,34,2,.9);p.L(-8,50,-8,-21,6,0,.65);p.L(0,-23,0,-47,2,3);p.E(3*Sin(4*a),-57,7,15+2*Sin(9*a));for(int i=1;i<=5;i++)p.O(0,-56,i*12,0,.06+.015*Sin(a*5));
        }),
        new(45,"Украшения","Карамельная трость",static p=>
        {
            var a=p.A; 
            p.L(15,-37,15,77,18,2);p.Arc(-12,-37,27,PI,PI,18,2);for(int i=0;i<6;i++)p.L(9,i*18-33,21,i*18-26,6,1);p.Arc(-12,-37,27,3.6,.33,18,1);p.Arc(-12,-37,27,4.6,.33,18,1);p.Spark(15,-40,6+2*Cos(a));
        }),
        new(46,"Украшения","Тёплая гирлянда",static p=>
        {
            var a=p.A; var n=p.N; 
            for(int i=0;i<=n;i++){double x=i*336.0/n-168,y=40-65*x*x/28224,k=x+336.0/n;if(i<n)p.L(x,y,k,40-65*k*k/28224,1,1);p.L(x,y,x,y+12,1,2);p.O(x,y+15,5,i%2);p.O(x,y+15,14,i%2,.2+.17*Cos(a*2-i*.8));}
        }),
        new(47,"Украшения","Венок",static p=>
        {
            var a=p.A; 
            for(int i=0;i<36;i++){double v=i*Tau/36;p.Ray(0,0,v,58,87,9,1,.75);p.O(70*Cos(v),70*Sin(v),i%4==0?6:2,0,.65+.34*Cos(v*4+a));}p.Spark(0,-73,12);
        }),
        new(48,"Украшения","Колокольчик",static p=>
        {
            var a=p.A; 
            double k=9*Sin(a*3);p.Arc(k,-10,32,PI,PI,5);p.L(k-32,-10,k-43,30,5);p.L(k+32,-10,k+43,30,5);p.E(k,31,44,7,0,1,4);p.O(k*2,39,9,1);p.E(k,-49,7,7,1,1,3);
        }),
        new(49,"Украшения","Праздничная надпись",static p=>
        {
            var a=p.A; 
            p.S(p.Text,0,0,25);p.L(-104,24,104,24,1,1);p.Spark(104*Sin(a),24,8);p.Spark(-104*Sin(a),-23,5,1);
        }),
        new(50,"Украшения","Карманные часы",static p=>
        {
            var d=p.Now; var sec=(p.Now.Second+p.Now.Millisecond*.001)*Tau/60; 
            p.E(0,-88,15,14,0,.9,4);p.O(0,0,76,3,.8);p.E(0,0,76,76,0,1,4);for(int i=0;i<12;i++)p.Ray(0,0,PI*i/6,61,68,2);p.S(d.ToString("HH:mm"),0,-4,29);p.S(d.ToString("dd MMM",ru),0,24,15,1);p.Ray(0,0,sec-PI/2,44,61,2,1);
        }),
        new(51,"Украшения","Хрустальная звезда",static p=>
        {
            var a=p.A; 
            for(int i=0;i<10;i++){double u=a+i*PI/5,v=u+PI/5,r=i%2==0?87:38;p.L(r*Cos(u),r*Sin(u),(125-r)*Cos(v),(125-r)*Sin(v),3,0);p.Ray(0,0,u,0,r,1,1,.8);}p.Spark(0,0,14);
        }),
        new(52,"Украшения","Золотая цепочка",static p=>
        {
            var a=p.A; var n=p.N; 
            for(int i=0;i<n;i++){double x=i*276.0/n-138;p.E(x,22*Sin(x*.021+a),151.0/n,6+4*Cos(i*PI+a),i%2,.9,3);}
        }),
        new(53,"Украшения","Салют",static p=>
        {
            var n=p.N; var t=p.T; 
            for(int i=0;i<2*n;i++){double v=Tau*i/(2*n),u=(t+i%2*.5)%1,r=(1-Pow(1-u,3))*(50+75*p.R(i));double x=r*Cos(v),y=r*Sin(v)+u*u*73-18;p.L(x*.81,y-10*u,x,y,2,i%2,1-u);p.Spark(x,y,6,i%2,Sin(PI*u));}
        }),
        new(54,"Украшения","Снежный человек",static p=>
        {
            var a=p.A; 
            p.O(0,46,46,2);p.O(0,-14,33,2);p.O(0,-63,23,2);p.O(-8,-68,3,3);p.O(8,-68,3,3);p.L(0,-61,18,-57,5);p.L(-22,-43,24,-43,9,1);p.L(21,-43,57,-33+Sin(a*2)*8,8,1);for(int i=0;i<3;i++)p.O(0,-17+i*23,4,3);
        }),
        new(55,"Обсерватория","Рождение звезды",static p=>
        {
            var a=p.A; var n=p.N; var t=p.T; 
            for(int i=0;i<n;i++){double v=i*Tau/n+a,r=(1-t)*117;p.Ray(0,0,v,r,r+9,2,i%2,Sin(t*PI));}p.Spark(0,0,9+69*Pow(t,5),0,1-Pow(t,24));
        }),
        new(56,"Обсерватория","Пояс астероидов",static p=>
        {
            var a=p.A; var n=p.N; 
            p.O(0,0,41,1);p.Arc(0,0,35,3.54,1.3,4,0,.7);for(int i=0;i<4*n;i++){double v=a+p.R(i)*Tau,r=87+p.R(i+123)*22;if(Sin(v)>0||Abs(Cos(v))>.45)p.O(r*Cos(v),r*(.24*Sin(v)-.31*Cos(v)),1+p.R(i)*2.5);}
        }),
        new(57,"Обсерватория","Млечный путь",static p=>
        {
            var a=p.A; var n=p.N; 
            for(int i=0;i<n*7;i++){double u=p.R(i)*2-1,v=p.R(i+200)*2-1;p.O(u*174,v*41*Cos(u*1.52)-u*63,1+2*p.R(i+50),i%3,.53+.4*Cos(a*i%Tau+i));}
        }),
        new(58,"Обсерватория","Комета",static p=>
        {
            var a=p.A; var t=p.T; 
            for(int i=0;i<45;i++){double u=t-i*.006,x=u*450-225,y=60*Cos(PI*u);p.O(x,y,1+5*(1-i/45.0),i%2,(1-i/45.0)*Max(0,Sin(t*PI)));}p.Spark(450*t-225,60*Cos(a/2),17,0,Sin(PI*t));
        }),
        new(59,"Обсерватория","Двойное солнце",static p=>
        {
            var a=p.A; 
            for(int i=0;i<2;i++){double x=68*Cos(a+PI*i),y=32*Sin(a+PI*i);p.O(x,y,23+i*7,i);for(int j=0;j<4;j++)p.O(x,y,34+j*9,i,.08);p.Spark(x-8,y-7,10,2);}
        }),
        new(60,"Обсерватория","Галактика",static p=>
        {
            var a=p.A; 
            for(int j=0;j<3;j++)for(int i=0;i<48;i++){double r=i*2.35,v=a+j*Tau/3+Sqrt(i)*.97;p.O(r*Cos(v),r*.63*Sin(v),3-i*.036,j,.86);}p.Spark(0,0,20);
        }),
        new(61,"Обсерватория","Радиотелескоп",static p=>
        {
            var a=p.A; var n=p.N; 
            for(int i=1;i<=4;i++)p.E(0,0,i*21,i*21,1,.4,1);for(int i=0;i<16;i++)p.Ray(0,0,a-i*.04,0,84,3,0,1-i/16.0);for(int j=0;j<n;j++){double v=Tau*p.R(j);p.O(Cos(v)*74*p.R(j+50),Sin(v)*74*p.R(j+50),3,0,1-(a-v+Tau)%Tau/Tau);}
        }),
        new(62,"Обсерватория","Лунное затмение",static p=>
        {
            var a=p.A; 
            for(int i=1;i<=6;i++)p.O(0,0,56+i*5,0,.07);p.O(0,0,57);p.O(77*Sin(a),6,56,3);p.Spark(-51,17,8,2,Pow(Cos(a),8));
        }),
        new(63,"Обсерватория","Зенит",static p=>
        {
            var a=p.A; 
            p.E(0,0,91,91,1,.7,1);for(int i=0;i<32;i++)p.Ray(0,0,i*PI/16,83,i%4==0?97:88,1);p.S("С",0,-111);p.S("Ю",0,111);p.S("З",-110,0);p.S("В",110,0);p.Ray(0,0,-PI/2+.24*Sin(a),-60,67,4,1);p.Spark(0,0,11);
        }),
        new(64,"Обсерватория","Лиссажу",static p=>
        {
            var a=p.A; 
            for(int i=0;i<88;i++){double u=i*Tau/88,q=u+Tau/88;p.L(111*Sin(u*3+a),65*Cos(u*2),111*Sin(q*3+a),65*Cos(q*2),2,i%2,.76);}p.Spark(111*Sin(a),65,8);
        }),
        new(65,"Обсерватория","Планетарий",static p=>
        {
            var a=p.A; 
            p.Spark(0,0,19);for(int i=1;i<=4;i++){double v=i+(5-i)*a;p.E(0,0,i*32,i*21,1,.36,1);p.O(i*32*Cos(v),i*21*Sin(v),4+i,i%2);}
        }),
        new(66,"Обсерватория","Утренняя звезда",static p=>
        {
            var a=p.A; 
            for(int i=0;i<16;i++){double r=25+36*Pow(Cos(i*PI/4),4)+11*Cos(i+a);p.Ray(0,0,i*PI/8+a,9,r,2,i%2);}p.O(0,0,12,2);p.O(0,0,37,0,.16);
        }),
        new(67,"Обсерватория","Спутник",static p=>
        {
            var a=p.A; 
            double x=99*Cos(a),y=56*Sin(a);p.E(0,0,99,56,0,.5,1);p.O(0,0,35,1);p.L(x-32,y,x+32,y,2);p.L(x-28,y,x-13,y,14,1);p.L(x+13,y,x+28,y,14,1);p.O(x,y,7,2);p.Spark(x,y-8,5,0,Abs(Sin(a*6)));
        }),
        new(68,"Обсерватория","Полярный маршрут",static p=>
        {
            var a=p.A; var n=p.N; 
            for(int i=0;i<n;i++){double x=p.R(i)*260-130,y=p.R(i+40)*146-73;if(i>0)p.L(p.R(i-1)*260-130,p.R(i+39)*146-73,x,y,1,1,.7);p.Spark(x,y,3+6*Pow(Max(0,Cos(a-Tau*i/n)),8));}
        }),
        new(69,"Обсерватория","Небесный купол",static p=>
        {
            var a=p.A; 
            for(int i=-3;i<=3;i++)p.E(0,0,7+Abs(i*28+6*Sin(a)),95,1,.31,1);for(int i=-3;i<=3;i++){double y=i*21;p.E(0,y,Sqrt(95*95-y*y),12,0,.48,1);}p.Spark(95*Cos(a),12*Sin(a),8);
        }),
        new(70,"Обсерватория","Звездопад",static p=>
        {
            var n=p.N; var t=p.T; 
            for(int i=0;i<n;i++){double f=(2*t+p.R(i))%1,x=360*p.R(i+80)-100-f*123,y=f*168-84;p.L(x+35,y-42,x,y,2,i%2,Sin(f*PI)*.5);p.Spark(x,y,6,i%2,Sin(f*PI));}
        }),
        new(71,"Световая мастерская","Неоновая вывеска",static p=>
        {
            var a=p.A; 
            for(int i=4;i>=0;i--)p.S(p.Text,0,0,29+i,i==0?2:1,i==0?.97:.14+.08*Sin(a*3));p.L(-88,26,88,26,2,0,.7+.3*Cos(a));
        }),
        new(72,"Световая мастерская","Телеграф",static p=>
        {
            var t=p.T; 
            int k=(int)(p.Text.Length*(1-Abs(2*t-1)));p.S(p.Text[..k]+"▏",0,0,24);for(int i=0;i<20;i++)p.L(8*i-79,28,8*i-76,28,2,1,i<20*t?1:.2);
        }),
        new(73,"Световая мастерская","Кружево",static p=>
        {
            var a=p.A; var n=p.N; 
            for(int i=0;i<n;i++){double v=i*Tau/n;double x=46*Cos(v),y=46*Sin(v);p.E(x,y,38+Sin(a)*9,38+Sin(a)*9,i%2,.65,1);}p.Spark(0,0,8);
        }),
        new(74,"Световая мастерская","Стеклянный куб",static p=>
        {
            var a=p.A; 
            double[] x=new double[8],y=new double[8];for(int i=0;i<8;i++){double u=(i%2*2-1)*60,v=(i/2%2*2-1)*60,z=(i/4*2-1)*60,q=v*Cos(a)-u*Sin(a),k=340/(380+q*.85+z*.5);x[i]=(u*Cos(a)+v*Sin(a))*k;y[i]=(z*.85-q*.5)*k;}for(int i=0;i<8;i++){foreach(int axis in new[]{1,2,4})if((i&axis)==0)p.L(x[i],y[i],x[i+axis],y[i+axis],2,axis%2,.9);p.O(x[i],y[i],4,2);}
        }),
        new(75,"Световая мастерская","Кинетическая сфера",static p=>
        {
            var a=p.A; var n=p.N; 
            for(int i=0;i<6*n;i++){double h=1-(2*i+1.0)/(6*n),r=Sqrt(1-h*h),v=i*2.39996+a,z=r*Sin(v),u=r*Cos(v);p.O(u*91,(h*.93+z*.37)*91,2.4+1.45*z,i%2,.58+.4*z);}
        }),
        new(76,"Световая мастерская","Медуза",static p=>
        {
            var a=p.A; 
            p.Arc(0,-5,51,PI,PI,5,1);p.E(0,-5,53,8,1,.6,3);for(int i=0;i<8;i++)for(int j=0;j<12;j++){double x=i*12-42,u=a*2+i+j*.4;p.L(x+9*Sin(u),j*7,x+9*Sin(u+.4),j*7+7,2,i%2,1-j*.07);}
        }),
        new(77,"Световая мастерская","Водная рябь",static p=>
        {
            var t=p.T; 
            for(int i=0;i<6;i++){double f=(t+i/6.0)%1;p.E(0,0,f*140,f*54,i%2,1-f,2);}p.Spark(0,-7,7);
        }),
        new(78,"Световая мастерская","Световой тоннель",static p=>
        {
            var a=p.A; var t=p.T; 
            for(int i=0;i<12;i++){double f=(t+i/12.0)%1,w=f*f*160,h=w*.55,x=18*Sin(a)*(1-f),y=14*Cos(a)*(1-f);p.L(x-w,y-h,x+w,y-h,2,1,1-f);p.L(x-w,y+h,x+w,y+h,2,1,1-f);p.L(x-w,y-h,x-w,y+h,2,0,1-f);p.L(x+w,y-h,x+w,y+h,2,0,1-f);}
        }),
        new(79,"Световая мастерская","Калейдоскоп",static p=>
        {
            var a=p.A; 
            for(int i=0;i<8;i++)for(int j=0;j<6;j++){double v=i*PI/4+Sin(a+j)*.31,r=26+j*13;p.E(r*Cos(v),r*Sin(v),8,8,j%2,.8,2);p.Ray(0,0,v,r-10,r+10,1,2,.48);}
        }),
        new(80,"Световая мастерская","Световая ткань",static p=>
        {
            var a=p.A; 
            for(int i=-18;i<=18;i++){double x=i*8;p.L(x,-63,100*Cos(a+i*.14),61,1,i%2==0?0:1,.6);p.L(x,63,110*Sin(a+i*.12),-61,1,2,.28);}
        }),
        new(81,"Световая мастерская","Зеркало",static p=>
        {
            var a=p.A; var n=p.N; 
            for(int i=0;i<n;i++){double x=(i-n*.5)*260/n,h=7+55*Abs(Sin(a*2+i*.64)*Cos(a+i*.29));p.L(x,0,x,-h,5,0,.9);p.L(x,5,x,h*.75+5,4,1,.42);}p.L(-154,2,154,2,1,2);
        }),
        new(82,"Световая мастерская","Сердце",static p=>
        {
            var a=p.A; 
            for(int i=0;i<80;i++){double u=i*Tau/80,r=5+.35*Sin(3*a);double x=r*16*Pow(Sin(u),3),y=-r*(13*Cos(u)-5*Cos(2*u)-2*Cos(3*u)-Cos(4*u));p.O(x,y,2+Pow(Max(0,Cos(u-a)),14)*4,i%2);}
        }),
        new(83,"Световая мастерская","Открытка",static p=>
        {
            var a=p.A; 
            p.L(-118,0,118,0,64,3,.75);p.L(-128,-35,128,-35,1);p.L(-128,35,128,35,1);p.S(p.Text,0,0,19,2);p.Spark(126,35,8+Sin(a)*3);p.Spark(-126,-35,8-Cos(a)*3,1);
        }),
        new(84,"Световая мастерская","Математическая роза",static p=>
        {
            var a=p.A; 
            for(int i=0;i<150;i++){double v=Tau*i/150,r=Cos(5*v+a)*90;p.O(r*Cos(v),r*Sin(v),2,i%2);}
        }),
        new(85,"Световая мастерская","Маяк",static p=>
        {
            var a=p.A; 
            for(int i=0;i<17;i++)p.Ray(0,0,a-i*.023,13,135,4,1,.5-i*.029);p.O(0,0,12);p.E(0,0,32+4*Sin(a*4),32+4*Sin(a*4),0,.68,2);
        }),
        new(86,"Световая мастерская","Золотая волна",static p=>
        {
            var a=p.A; 
            for(int j=0;j<6;j++)for(int i=0;i<37;i++){double x=i*8-144;p.O(x,58*Sin(a+x*.018+j*.3)*Cos(x*.01),1.2+.22*j,j%2,.8);}
        }),
        new(87,"Зимний город","Набережная",static p=>
        {
            var a=p.A; var n=p.N; 
            for(int i=0;i<n;i++){double x=i*315.0/n-154,h=27+97*p.R(i);p.L(x,48,x,48-h,290.0/n,3);for(int j=0;j<h/15-1;j++)p.L(x-4,56-h+j*15,x+3,56-h+j*15,4,0,.6+.36*Sin(a+i+j));p.L(x,55,x+7*Sin(a+i),55+h*.4,4,1,.4);}
        }),
        new(88,"Зимний город","Канатная дорога",static p=>
        {
            var t=p.T; 
            p.L(-184,27,184,-70,2,1);for(int i=0;i<3;i++){double u=(t+i/3.0)%1,x=368*u-184,y=27-97*u;p.L(x,y,x,y+24,2);p.L(x-17,y+27,x+17,y+27,23,3);for(int j=-1;j<2;j++)p.L(x+12*j,y+24,x+12*j+3,y+24,7);}
        }),
        new(89,"Зимний город","Зимний парк",static p=>
        {
            var a=p.A; 
            for(int i=0;i<5;i++){double x=i*64-128;p.Tree(x,77,94+63*p.R(i),1);p.O(x+13,32,5);p.L(x+13,39,x+13,80,2);p.O(x+13,32,22,0,.12+.08*Sin(a+i));}p.L(-170,84,170,84,8,2,.7);
        }),
        new(90,"Зимний город","Домик с дымом",static p=>
        {
            var a=p.A; var t=p.T; 
            for(int i=-60;i<=60;i+=8)p.L(i,5,i,70,9,3);p.L(31,-4,31,-48,13,3);p.L(-74,8,0,-55,9,2);p.L(0,-55,74,8,9,2);for(int i=-1;i<=1;i++){double x=i*37;p.L(x,25,x,43,20,0,.88+.1*Sin(a+i));p.L(x,17,x,50,2,3);}for(int i=0;i<7;i++){double u=(t+i/7.0)%1;p.O(32+21*u+7*Sin(7*u),-55-64*u,8+14*u,2,.35*(1-u));}
        }),
        new(91,"Зимний город","Циферблат башни",static p=>
        {
            var min=(p.Now.Minute+p.Now.Second/60.0)*Tau/60; var hour=(p.Now.Hour%12+p.Now.Minute/60.0)*Tau/12; 
            p.L(0,-35,0,90,64,3);p.L(-36,-41,0,-91,7,1);p.L(0,-91,36,-41,7,1);p.O(0,-18,27,0);p.Ray(0,-18,hour-PI/2,0,14,4,3);p.Ray(0,-18,min-PI/2,0,20,2,3);p.Spark(0,-97,8);for(int i=0;i<3;i++)p.L(i*18-18,38,i*18-18,71,7,1);
        }),
        new(92,"Зимний город","Ледовый каток",static p=>
        {
            var a=p.A; 
            p.E(0,16,148,49,1,.24);p.E(0,16,148,49,2,.84,2);for(int i=0;i<4;i++){double v=a+i*1.57,x=124*Cos(v),y=16+34*Sin(v);p.O(x,y-20,5,2);p.L(x,y-15,x,y,6,i%2);p.L(x,y,x+12*Sin(v),y+9,3);p.L(x,y,x-9*Cos(v),y+6,3);}
        }),
        new(93,"Зимний город","Фуникулёр",static p=>
        {
            var a=p.A; 
            p.L(-156,66,156,-58,7,1);double x=127*Sin(a),y=4-.397*x;p.L(x-22,y-20,x+22,y-20,28,3);for(int i=-1;i<=1;i++)p.O(x+i*15,y-20,5);p.Spark(x+27,y-13,8);
        }),
        new(94,"Зимний город","Дальний поезд",static p=>
        {
            var t=p.T; 
            p.L(-190,37,190,37,4,1);for(int i=0;i<4;i++){double x=520*((t+i*.18)%1)-260;p.L(x-25,10,x+25,10,26,3);p.O(x-19,28,7);p.O(x+19,28,7);for(int j=-1;j<=1;j++)p.L(x+j*17,4,x+j*17,12,8,0);}
        }),
        new(95,"Зимний город","Огни проспекта",static p=>
        {
            var t=p.T; 
            for(int i=0;i<10;i++){double v=(t+i*.1)%1,k=v*v;foreach(int sign in new[]{-1,1}){double x=k*sign*163,y=111*k-55;p.L(x,y,x,y-k*59,1+k*2,1);p.Spark(x,y-k*59,3+9*k,0,Sin(PI*v));}}
        }),
        new(96,"Зимний город","Снежные вершины",static p=>
        {
            var a=p.A; 
            for(int i=0;i<3;i++){double x=i*110-110,h=97+47*p.R(i);for(int j=-12;j<=12;j++){double y=68-h*(1-Abs(j)/12.0);p.L(x+j*7.0,y,x+j*7.0,68,8,j<0?3:1,.81);if(Abs(j)<5)p.L(x+j*7,y,x+j*7,y+11+4*Sin(j),8,2,.9);}}p.Spark(80*Sin(a),-87,9);
        }),
        new(97,"Зимний город","Фейерверк над крышами",static p=>
        {
            var t=p.T; 
            for(int i=0;i<9;i++){double x=i*37-148;p.L(x,91,x,43-39*p.R(i),31,3);p.L(x,67,x,74,6,0);}for(int i=0;i<32;i++){double v=Tau*i/32,r=83*Sqrt(t);p.Ray(0,-59+t*t*41,v,r*.7,r,2,i%2,1-t);}
        }),
        new(98,"Зимний город","Тихое озеро",static p=>
        {
            var a=p.A; 
            p.O(-22,-45,38);for(int i=0;i<30;i++){double y=6+i*2.7,w=20+22*p.R(i),x=-22+Sin(y/6+a)*13;p.L(x-w,y,x+w,y,1.3,0,.85-y/120);}p.L(-158,2,158,2,2,1);
        }),
        new(99,"Зимний город","Часы на вокзале",static p=>
        {
            var a=p.A; var d=p.Now; 
            p.L(-68,-125,-68,-60,3,1);p.L(68,-125,68,-60,3,1);p.L(-79,-31,79,-31,69,3);p.S(d.ToString("HH:mm:ss"),0,-43,26);p.S(p.Text,0,-16,13,1);p.Spark(94,-56,6+2*Sin(a));
        }),
        new(100,"Зимний город","Полярис • город под стеклом",static p=>
        {
            var a=p.A; var n=p.N; var t=p.T; var d=p.Now; 
            p.E(0,-6,111,111,3,.72);p.E(0,39,95,34,1,.28);for(int i=0;i<3;i++){double v=a+i*Tau/3;p.Spark(54*Cos(v),-63+13*Sin(v),5+i*2,i%2);}for(int j=0;j<2;j++)for(int i=0;i<10;i++){double v=a+i*Tau/10,z=Sin(v);if((z>0?1:0)!=j)continue;double k=226/(260-54*z),x=82*Cos(v)*k,y=34+24*z,h=23+20*p.R(i);if(i%2==0){p.Tree(x,y,56*k,1);p.Spark(x,y-56*k,4);}else{p.L(x,y,x,y-h*k,24*k,3);p.L(x-14*k,y-h*k,x,y-(h+15)*k,4*k,2);p.L(x,y-(h+15)*k,x+14*k,y-h*k,4*k,2);p.L(x,y-h*k*.7,x,y-h*k*.4,7*k,0,.76+.22*Cos(i+a*3));}}for(int i=0;i<n*3;i++){double u=(t+p.R(i+123))%1,x=180*p.R(i)-90,y=178*u-94;if(x*x+y*y<9300)p.O(x,y,1+i%3*.45,2,Sin(PI*u));}p.E(0,-6,111,111,1,.9,2);p.Arc(0,-6,101,3.54,.99,4,2,.75);p.L(-65,98,65,98,20,3);p.L(-71,109,71,109,5);p.S(d.ToString("HH:mm:ss"),0,94,15);
        }),
    ];
    public static readonly IReadOnlyDictionary<int,Motif> Lookup=List.ToDictionary(x=>x.Id);
}
