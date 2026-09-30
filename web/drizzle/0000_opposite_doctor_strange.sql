CREATE TYPE "public"."assinatura_status" AS ENUM('ativa', 'inadimplente', 'cancelada', 'encerrando');--> statement-breakpoint
CREATE TYPE "public"."canal" AS ENUM('estavel', 'beta');--> statement-breakpoint
CREATE TYPE "public"."cobranca_status" AS ENUM('pendente', 'aprovada', 'recusada', 'estornada');--> statement-breakpoint
CREATE TYPE "public"."licenca_status" AS ENUM('ativa', 'inadimplente', 'suspensa');--> statement-breakpoint
CREATE TYPE "public"."papel" AS ENUM('cliente', 'admin');--> statement-breakpoint
CREATE TYPE "public"."plano" AS ENUM('mensal', 'anual');--> statement-breakpoint
CREATE TYPE "public"."provedor" AS ENUM('mercadopago', 'paypal');--> statement-breakpoint
CREATE TABLE "assinaturas" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
	"usuario_id" uuid NOT NULL,
	"provedor" "provedor" NOT NULL,
	"ref_externa" text NOT NULL,
	"plano" "plano" NOT NULL,
	"status" "assinatura_status" DEFAULT 'ativa' NOT NULL,
	"periodo_ate" timestamp with time zone NOT NULL,
	"cancelada_em" timestamp with time zone,
	"criada_em" timestamp with time zone DEFAULT now() NOT NULL
);
--> statement-breakpoint
CREATE TABLE "ativacoes" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
	"licenca_id" uuid NOT NULL,
	"impressao_digital" text NOT NULL,
	"apelido" text,
	"token_hash" text,
	"primeiro_acesso" timestamp with time zone DEFAULT now() NOT NULL,
	"ultimo_acesso" timestamp with time zone DEFAULT now() NOT NULL,
	"solta_em" timestamp with time zone
);
--> statement-breakpoint
CREATE TABLE "autorizacoes" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
	"codigo_hash" text NOT NULL,
	"usuario_id" uuid NOT NULL,
	"desafio" text NOT NULL,
	"impressao_digital" text NOT NULL,
	"apelido" text,
	"expira_em" timestamp with time zone NOT NULL,
	"usado_em" timestamp with time zone,
	"criado_em" timestamp with time zone DEFAULT now() NOT NULL
);
--> statement-breakpoint
CREATE TABLE "cobrancas" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
	"usuario_id" uuid NOT NULL,
	"assinatura_id" uuid,
	"provedor" "provedor" NOT NULL,
	"ref_externa" text NOT NULL,
	"valor_centavos" integer NOT NULL,
	"moeda" text NOT NULL,
	"status" "cobranca_status" NOT NULL,
	"paga_em" timestamp with time zone,
	"criada_em" timestamp with time zone DEFAULT now() NOT NULL
);
--> statement-breakpoint
CREATE TABLE "eventos_webhook" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
	"provedor" "provedor" NOT NULL,
	"evento_externo" text NOT NULL,
	"carga" jsonb NOT NULL,
	"recebido_em" timestamp with time zone DEFAULT now() NOT NULL,
	"processado_em" timestamp with time zone,
	"erro" text,
	"tentativas" integer DEFAULT 0 NOT NULL
);
--> statement-breakpoint
CREATE TABLE "licencas" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
	"usuario_id" uuid NOT NULL,
	"assinatura_id" uuid,
	"numero" text NOT NULL,
	"plano" "plano" NOT NULL,
	"status" "licenca_status" DEFAULT 'ativa' NOT NULL,
	"max_maquinas" integer DEFAULT 2 NOT NULL,
	"valida_ate" timestamp with time zone NOT NULL,
	"criada_em" timestamp with time zone DEFAULT now() NOT NULL
);
--> statement-breakpoint
CREATE TABLE "registro_acoes" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
	"autor_id" uuid,
	"acao" text NOT NULL,
	"alvo" text,
	"detalhe" jsonb,
	"em" timestamp with time zone DEFAULT now() NOT NULL
);
--> statement-breakpoint
CREATE TABLE "usuarios" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
	"auth_id" uuid NOT NULL,
	"email" text NOT NULL,
	"nome" text,
	"papel" "papel" DEFAULT 'cliente' NOT NULL,
	"criado_em" timestamp with time zone DEFAULT now() NOT NULL
);
--> statement-breakpoint
CREATE TABLE "versoes" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
	"versao" text NOT NULL,
	"canal" "canal" DEFAULT 'estavel' NOT NULL,
	"arquivo" text NOT NULL,
	"sha256" text NOT NULL,
	"tamanho_bytes" bigint NOT NULL,
	"notas" text,
	"publicada_em" timestamp with time zone DEFAULT now() NOT NULL
);
--> statement-breakpoint
ALTER TABLE "assinaturas" ADD CONSTRAINT "assinaturas_usuario_id_usuarios_id_fk" FOREIGN KEY ("usuario_id") REFERENCES "public"."usuarios"("id") ON DELETE restrict ON UPDATE no action;--> statement-breakpoint
ALTER TABLE "ativacoes" ADD CONSTRAINT "ativacoes_licenca_id_licencas_id_fk" FOREIGN KEY ("licenca_id") REFERENCES "public"."licencas"("id") ON DELETE cascade ON UPDATE no action;--> statement-breakpoint
ALTER TABLE "autorizacoes" ADD CONSTRAINT "autorizacoes_usuario_id_usuarios_id_fk" FOREIGN KEY ("usuario_id") REFERENCES "public"."usuarios"("id") ON DELETE cascade ON UPDATE no action;--> statement-breakpoint
ALTER TABLE "cobrancas" ADD CONSTRAINT "cobrancas_usuario_id_usuarios_id_fk" FOREIGN KEY ("usuario_id") REFERENCES "public"."usuarios"("id") ON DELETE restrict ON UPDATE no action;--> statement-breakpoint
ALTER TABLE "cobrancas" ADD CONSTRAINT "cobrancas_assinatura_id_assinaturas_id_fk" FOREIGN KEY ("assinatura_id") REFERENCES "public"."assinaturas"("id") ON DELETE set null ON UPDATE no action;--> statement-breakpoint
ALTER TABLE "licencas" ADD CONSTRAINT "licencas_usuario_id_usuarios_id_fk" FOREIGN KEY ("usuario_id") REFERENCES "public"."usuarios"("id") ON DELETE restrict ON UPDATE no action;--> statement-breakpoint
ALTER TABLE "licencas" ADD CONSTRAINT "licencas_assinatura_id_assinaturas_id_fk" FOREIGN KEY ("assinatura_id") REFERENCES "public"."assinaturas"("id") ON DELETE set null ON UPDATE no action;--> statement-breakpoint
ALTER TABLE "registro_acoes" ADD CONSTRAINT "registro_acoes_autor_id_usuarios_id_fk" FOREIGN KEY ("autor_id") REFERENCES "public"."usuarios"("id") ON DELETE set null ON UPDATE no action;--> statement-breakpoint
CREATE UNIQUE INDEX "assinaturas_provedor_ref_idx" ON "assinaturas" USING btree ("provedor","ref_externa");--> statement-breakpoint
CREATE INDEX "assinaturas_usuario_idx" ON "assinaturas" USING btree ("usuario_id");--> statement-breakpoint
CREATE UNIQUE INDEX "ativacoes_licenca_maquina_idx" ON "ativacoes" USING btree ("licenca_id","impressao_digital");--> statement-breakpoint
CREATE UNIQUE INDEX "autorizacoes_codigo_idx" ON "autorizacoes" USING btree ("codigo_hash");--> statement-breakpoint
CREATE INDEX "autorizacoes_expira_idx" ON "autorizacoes" USING btree ("expira_em");--> statement-breakpoint
CREATE UNIQUE INDEX "cobrancas_provedor_ref_idx" ON "cobrancas" USING btree ("provedor","ref_externa");--> statement-breakpoint
CREATE INDEX "cobrancas_usuario_idx" ON "cobrancas" USING btree ("usuario_id");--> statement-breakpoint
CREATE INDEX "cobrancas_paga_em_idx" ON "cobrancas" USING btree ("paga_em");--> statement-breakpoint
CREATE UNIQUE INDEX "eventos_provedor_externo_idx" ON "eventos_webhook" USING btree ("provedor","evento_externo");--> statement-breakpoint
CREATE INDEX "eventos_pendentes_idx" ON "eventos_webhook" USING btree ("processado_em");--> statement-breakpoint
CREATE UNIQUE INDEX "licencas_numero_idx" ON "licencas" USING btree ("numero");--> statement-breakpoint
CREATE INDEX "licencas_usuario_idx" ON "licencas" USING btree ("usuario_id");--> statement-breakpoint
CREATE INDEX "registro_acoes_em_idx" ON "registro_acoes" USING btree ("em");--> statement-breakpoint
CREATE UNIQUE INDEX "usuarios_auth_id_idx" ON "usuarios" USING btree ("auth_id");--> statement-breakpoint
CREATE UNIQUE INDEX "usuarios_email_idx" ON "usuarios" USING btree ("email");--> statement-breakpoint
CREATE UNIQUE INDEX "versoes_canal_versao_idx" ON "versoes" USING btree ("canal","versao");