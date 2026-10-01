CREATE TYPE "public"."ticket_assunto" AS ENUM('hardware', 'pagamento', 'tecnico', 'outro');--> statement-breakpoint
CREATE TYPE "public"."ticket_status" AS ENUM('aberto', 'respondido', 'resolvido');--> statement-breakpoint
CREATE TABLE "mensagens" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
	"ticket_id" uuid NOT NULL,
	"autor_id" uuid,
	"de_admin" boolean NOT NULL,
	"corpo" text NOT NULL,
	"criada_em" timestamp with time zone DEFAULT now() NOT NULL
);
--> statement-breakpoint
CREATE TABLE "tickets" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
	"usuario_id" uuid NOT NULL,
	"assunto" "ticket_assunto" NOT NULL,
	"titulo" text NOT NULL,
	"status" "ticket_status" DEFAULT 'aberto' NOT NULL,
	"criado_em" timestamp with time zone DEFAULT now() NOT NULL,
	"atualizado_em" timestamp with time zone DEFAULT now() NOT NULL,
	"resolvido_em" timestamp with time zone
);
--> statement-breakpoint
ALTER TABLE "licencas" ALTER COLUMN "max_maquinas" SET DEFAULT 1;--> statement-breakpoint
ALTER TABLE "mensagens" ADD CONSTRAINT "mensagens_ticket_id_tickets_id_fk" FOREIGN KEY ("ticket_id") REFERENCES "public"."tickets"("id") ON DELETE cascade ON UPDATE no action;--> statement-breakpoint
ALTER TABLE "mensagens" ADD CONSTRAINT "mensagens_autor_id_usuarios_id_fk" FOREIGN KEY ("autor_id") REFERENCES "public"."usuarios"("id") ON DELETE set null ON UPDATE no action;--> statement-breakpoint
ALTER TABLE "tickets" ADD CONSTRAINT "tickets_usuario_id_usuarios_id_fk" FOREIGN KEY ("usuario_id") REFERENCES "public"."usuarios"("id") ON DELETE cascade ON UPDATE no action;--> statement-breakpoint
CREATE INDEX "mensagens_ticket_idx" ON "mensagens" USING btree ("ticket_id","criada_em");--> statement-breakpoint
CREATE INDEX "tickets_usuario_idx" ON "tickets" USING btree ("usuario_id");--> statement-breakpoint
CREATE INDEX "tickets_status_atualizado_idx" ON "tickets" USING btree ("status","atualizado_em");--> statement-breakpoint
-- O padrao novo so vale para licenca nova. As que ja existem precisam descer junto,
-- senao a regra de uma maquina por conta nasce valendo so para quem chegar depois.
-- Excecao continua possivel: o painel de administracao sobe o limite por licenca.
UPDATE "licencas" SET "max_maquinas" = 1 WHERE "max_maquinas" > 1;
