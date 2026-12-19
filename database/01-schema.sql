--
-- PostgreSQL database dump
--

\restrict 3dBrfVEeV2Ovs3xSPSFIrXbecb0l3bK7WzTHHzf6tenXIetkNvvUFik21dfFedb

-- Dumped from database version 18.6
-- Dumped by pg_dump version 18.6

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET transaction_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

SET default_tablespace = '';

SET default_table_access_method = heap;

--
-- Name: BagComponents; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."BagComponents" (
    "BagComponentId" bigint NOT NULL,
    "BagId" bigint NOT NULL,
    "ProductComponentId" bigint NOT NULL,
    "PlannedQty" integer NOT NULL,
    "ActualQty" integer,
    "Status" character varying(20) DEFAULT 'Bekliyor'::character varying NOT NULL,
    "OperatorId" bigint,
    "StartedAt" timestamp with time zone,
    "CompletedAt" timestamp with time zone
);


--
-- Name: BagComponents_BagComponentId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public."BagComponents_BagComponentId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: BagComponents_BagComponentId_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public."BagComponents_BagComponentId_seq" OWNED BY public."BagComponents"."BagComponentId";


--
-- Name: Bags; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."Bags" (
    "BagId" bigint NOT NULL,
    "DistributionId" bigint NOT NULL,
    "BagNo" integer NOT NULL,
    "PlannedQty" integer NOT NULL,
    "ActualQty" integer,
    "Status" character varying(20) DEFAULT 'Bekliyor'::character varying NOT NULL,
    "DeviationNote" character varying(250),
    "StartedAt" timestamp with time zone,
    "CompletedAt" timestamp with time zone,
    "CompletedBy" bigint
);


--
-- Name: Bags_BagId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public."Bags_BagId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: Bags_BagId_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public."Bags_BagId_seq" OWNED BY public."Bags"."BagId";


--
-- Name: Distribution; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."Distribution" (
    "DistributionId" bigint NOT NULL,
    "Color" character varying(50) NOT NULL,
    "BatchNo" integer NOT NULL,
    "Size" character varying(20) NOT NULL,
    "PlannedQty" integer NOT NULL,
    "OrderId" bigint NOT NULL
);


--
-- Name: Distribution_DistributionId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public."Distribution_DistributionId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: Distribution_DistributionId_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public."Distribution_DistributionId_seq" OWNED BY public."Distribution"."DistributionId";


--
-- Name: LoginAttempts; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."LoginAttempts" (
    "AttemptId" bigint NOT NULL,
    "IpAddress" character varying(45) NOT NULL,
    "LastUserName" character varying(50),
    "FailedCount" integer DEFAULT 0 NOT NULL,
    "LastAttemptAt" timestamp with time zone DEFAULT now() NOT NULL,
    "BannedUntil" timestamp with time zone
);


--
-- Name: LoginAttempts_AttemptId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public."LoginAttempts_AttemptId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: LoginAttempts_AttemptId_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public."LoginAttempts_AttemptId_seq" OWNED BY public."LoginAttempts"."AttemptId";


--
-- Name: Logs; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."Logs" (
    "LogID" bigint NOT NULL,
    "UserId" bigint,
    "LogType" character varying(10) NOT NULL,
    "Message" text NOT NULL,
    "OrderId" bigint,
    "BagId" bigint,
    "CreatedAt" timestamp with time zone DEFAULT now() NOT NULL
);


--
-- Name: Logs_LogID_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public."Logs_LogID_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: Logs_LogID_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public."Logs_LogID_seq" OWNED BY public."Logs"."LogID";


--
-- Name: MlPredictions; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."MlPredictions" (
    "PredictionId" bigint NOT NULL,
    "OrderId" bigint NOT NULL,
    "EstimatedBagMinutes" integer NOT NULL,
    "DelayRiskDays" integer NOT NULL,
    "RemainingWorkHours" numeric(6,2) NOT NULL,
    "PredictedAt" timestamp with time zone DEFAULT now() NOT NULL
);


--
-- Name: MlPredictions_PredictionId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public."MlPredictions_PredictionId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: MlPredictions_PredictionId_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public."MlPredictions_PredictionId_seq" OWNED BY public."MlPredictions"."PredictionId";


--
-- Name: Orders; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."Orders" (
    "OrderNo" bigint NOT NULL,
    "CustomerName" character varying(150) NOT NULL,
    "OrderName" character varying(200) NOT NULL,
    "DeliveryDate" date NOT NULL,
    "BagCapacity" integer NOT NULL,
    "Status" character varying(20) DEFAULT 'Bekliyor'::character varying NOT NULL,
    "CreatedBy" bigint NOT NULL,
    "CreatedAt" timestamp with time zone DEFAULT now() NOT NULL,
    "StartedAt" timestamp with time zone,
    "CompletedAt" timestamp with time zone
);


--
-- Name: Orders_OrderNo_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public."Orders_OrderNo_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: Orders_OrderNo_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public."Orders_OrderNo_seq" OWNED BY public."Orders"."OrderNo";


--
-- Name: ProductComponents; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."ProductComponents" (
    "ProductComponentsID" bigint NOT NULL,
    "ComponentName" character varying(100) NOT NULL,
    "Multiplier" integer DEFAULT 1 NOT NULL,
    "ComponentTime" integer NOT NULL,
    "OrderId" bigint NOT NULL
);


--
-- Name: ProductComponents_ProductComponentsID_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public."ProductComponents_ProductComponentsID_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: ProductComponents_ProductComponentsID_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public."ProductComponents_ProductComponentsID_seq" OWNED BY public."ProductComponents"."ProductComponentsID";


--
-- Name: Users; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."Users" (
    "UserId" bigint NOT NULL,
    "UserName" character varying(50) NOT NULL,
    "PasswordHash" character varying(255) NOT NULL,
    "Role" character varying(20) DEFAULT 'Operatör'::character varying NOT NULL,
    "FullName" character varying(100) NOT NULL,
    "IsActive" boolean DEFAULT true NOT NULL,
    "CreatedAt" timestamp with time zone DEFAULT now() NOT NULL
);


--
-- Name: Users_UserId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public."Users_UserId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: Users_UserId_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public."Users_UserId_seq" OWNED BY public."Users"."UserId";


--
-- Name: WorkshopSettings; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."WorkshopSettings" (
    "SettingId" integer NOT NULL,
    "MachineCount" integer DEFAULT 8 NOT NULL,
    "DailyWorkHours" numeric(4,1) DEFAULT 23.0 NOT NULL,
    "UpdatedAt" timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT "WorkshopSettings_DailyWorkHours_check" CHECK ((("DailyWorkHours" > (0)::numeric) AND ("DailyWorkHours" <= (24)::numeric))),
    CONSTRAINT "WorkshopSettings_MachineCount_check" CHECK (("MachineCount" >= 1))
);


--
-- Name: WorkshopSettings_SettingId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public."WorkshopSettings_SettingId_seq"
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: WorkshopSettings_SettingId_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public."WorkshopSettings_SettingId_seq" OWNED BY public."WorkshopSettings"."SettingId";


--
-- Name: BagComponents BagComponentId; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."BagComponents" ALTER COLUMN "BagComponentId" SET DEFAULT nextval('public."BagComponents_BagComponentId_seq"'::regclass);


--
-- Name: Bags BagId; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Bags" ALTER COLUMN "BagId" SET DEFAULT nextval('public."Bags_BagId_seq"'::regclass);


--
-- Name: Distribution DistributionId; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Distribution" ALTER COLUMN "DistributionId" SET DEFAULT nextval('public."Distribution_DistributionId_seq"'::regclass);


--
-- Name: LoginAttempts AttemptId; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."LoginAttempts" ALTER COLUMN "AttemptId" SET DEFAULT nextval('public."LoginAttempts_AttemptId_seq"'::regclass);


--
-- Name: Logs LogID; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Logs" ALTER COLUMN "LogID" SET DEFAULT nextval('public."Logs_LogID_seq"'::regclass);


--
-- Name: MlPredictions PredictionId; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."MlPredictions" ALTER COLUMN "PredictionId" SET DEFAULT nextval('public."MlPredictions_PredictionId_seq"'::regclass);


--
-- Name: Orders OrderNo; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Orders" ALTER COLUMN "OrderNo" SET DEFAULT nextval('public."Orders_OrderNo_seq"'::regclass);


--
-- Name: ProductComponents ProductComponentsID; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."ProductComponents" ALTER COLUMN "ProductComponentsID" SET DEFAULT nextval('public."ProductComponents_ProductComponentsID_seq"'::regclass);


--
-- Name: Users UserId; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Users" ALTER COLUMN "UserId" SET DEFAULT nextval('public."Users_UserId_seq"'::regclass);


--
-- Name: WorkshopSettings SettingId; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."WorkshopSettings" ALTER COLUMN "SettingId" SET DEFAULT nextval('public."WorkshopSettings_SettingId_seq"'::regclass);


--
-- Name: BagComponents BagComponents_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."BagComponents"
    ADD CONSTRAINT "BagComponents_pkey" PRIMARY KEY ("BagComponentId");


--
-- Name: Bags Bags_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Bags"
    ADD CONSTRAINT "Bags_pkey" PRIMARY KEY ("BagId");


--
-- Name: Distribution Distribution_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Distribution"
    ADD CONSTRAINT "Distribution_pkey" PRIMARY KEY ("DistributionId");


--
-- Name: LoginAttempts LoginAttempts_IpAddress_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."LoginAttempts"
    ADD CONSTRAINT "LoginAttempts_IpAddress_key" UNIQUE ("IpAddress");


--
-- Name: LoginAttempts LoginAttempts_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."LoginAttempts"
    ADD CONSTRAINT "LoginAttempts_pkey" PRIMARY KEY ("AttemptId");


--
-- Name: Logs Logs_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Logs"
    ADD CONSTRAINT "Logs_pkey" PRIMARY KEY ("LogID");


--
-- Name: MlPredictions MlPredictions_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."MlPredictions"
    ADD CONSTRAINT "MlPredictions_pkey" PRIMARY KEY ("PredictionId");


--
-- Name: Orders Orders_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Orders"
    ADD CONSTRAINT "Orders_pkey" PRIMARY KEY ("OrderNo");


--
-- Name: ProductComponents ProductComponents_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."ProductComponents"
    ADD CONSTRAINT "ProductComponents_pkey" PRIMARY KEY ("ProductComponentsID");


--
-- Name: Users Users_UserName_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Users"
    ADD CONSTRAINT "Users_UserName_key" UNIQUE ("UserName");


--
-- Name: Users Users_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Users"
    ADD CONSTRAINT "Users_pkey" PRIMARY KEY ("UserId");


--
-- Name: WorkshopSettings WorkshopSettings_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."WorkshopSettings"
    ADD CONSTRAINT "WorkshopSettings_pkey" PRIMARY KEY ("SettingId");


--
-- Name: BagComponents BagComponents_BagId_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."BagComponents"
    ADD CONSTRAINT "BagComponents_BagId_fkey" FOREIGN KEY ("BagId") REFERENCES public."Bags"("BagId") NOT VALID;


--
-- Name: BagComponents BagComponents_OperatorId_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."BagComponents"
    ADD CONSTRAINT "BagComponents_OperatorId_fkey" FOREIGN KEY ("OperatorId") REFERENCES public."Users"("UserId") NOT VALID;


--
-- Name: BagComponents BagComponents_ProductComponentId_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."BagComponents"
    ADD CONSTRAINT "BagComponents_ProductComponentId_fkey" FOREIGN KEY ("ProductComponentId") REFERENCES public."ProductComponents"("ProductComponentsID") NOT VALID;


--
-- Name: Bags Bags_CompletedBy_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Bags"
    ADD CONSTRAINT "Bags_CompletedBy_fkey" FOREIGN KEY ("CompletedBy") REFERENCES public."Users"("UserId") NOT VALID;


--
-- Name: Bags Bags_DistributionId_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Bags"
    ADD CONSTRAINT "Bags_DistributionId_fkey" FOREIGN KEY ("DistributionId") REFERENCES public."Distribution"("DistributionId") NOT VALID;


--
-- Name: Distribution Distribution_OrderId_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Distribution"
    ADD CONSTRAINT "Distribution_OrderId_fkey" FOREIGN KEY ("OrderId") REFERENCES public."Orders"("OrderNo") NOT VALID;


--
-- Name: Logs Logs_BagId_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Logs"
    ADD CONSTRAINT "Logs_BagId_fkey" FOREIGN KEY ("BagId") REFERENCES public."Bags"("BagId") NOT VALID;


--
-- Name: Logs Logs_OrderId_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Logs"
    ADD CONSTRAINT "Logs_OrderId_fkey" FOREIGN KEY ("OrderId") REFERENCES public."Orders"("OrderNo") NOT VALID;


--
-- Name: Logs Logs_UserId_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Logs"
    ADD CONSTRAINT "Logs_UserId_fkey" FOREIGN KEY ("UserId") REFERENCES public."Users"("UserId") NOT VALID;


--
-- Name: MlPredictions MlPredictions_OrderId_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."MlPredictions"
    ADD CONSTRAINT "MlPredictions_OrderId_fkey" FOREIGN KEY ("OrderId") REFERENCES public."Orders"("OrderNo") NOT VALID;


--
-- Name: Orders Orders_CreatedBy_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Orders"
    ADD CONSTRAINT "Orders_CreatedBy_fkey" FOREIGN KEY ("CreatedBy") REFERENCES public."Users"("UserId") NOT VALID;


--
-- Name: ProductComponents ProductComponents_OrderId_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."ProductComponents"
    ADD CONSTRAINT "ProductComponents_OrderId_fkey" FOREIGN KEY ("OrderId") REFERENCES public."Orders"("OrderNo") NOT VALID;


--
-- PostgreSQL database dump complete
--

\unrestrict 3dBrfVEeV2Ovs3xSPSFIrXbecb0l3bK7WzTHHzf6tenXIetkNvvUFik21dfFedb

