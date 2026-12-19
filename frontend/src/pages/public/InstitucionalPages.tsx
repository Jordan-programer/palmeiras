import { PublicLayout } from "./PublicLayout";

export function SobrePage() {
  return (
    <PublicLayout>
      <section className="bg-forest text-ivory py-16 border-b border-gold/25">
        <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 space-y-3">
          <p className="text-xs uppercase tracking-[0.24em] text-gold-light">Identidade</p>
          <h1 className="font-display text-4xl sm:text-5xl">Sobre o Palmeiras Suite Hotel</h1>
        </div>
      </section>
      <section className="py-16">
        <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8 space-y-6 text-base text-charcoal-muted leading-relaxed">
          <p>
            Concebido como um refúgio urbano em Talatona, Luanda Sul, o Palmeiras Suite Hotel alia
            arquitectura contemporânea de linhas serenas a materiais naturais da região — madeiras
            tropicais, pedra clara e vegetação costeira.
          </p>
          <p>
            Com 36 suítes distribuídas por seis andares voltados para o Atlântico, a casa privilegia
            o descanso, a privacidade e o rigor de serviço em cada detalhe, desde o acolhimento na
            recepção até à mesa dos seus restaurantes.
          </p>
          <img
            src="/img/fachada.jpg"
            alt="Fachada do Palmeiras Suite Hotel"
            className="w-full h-80 object-cover rounded-sm border border-gold/25"
          />
        </div>
      </section>
    </PublicLayout>
  );
}

export function ServicosPage() {
  const servicos = [
    {
      titulo: "Transfer Privativo do Aeroporto",
      desc: "Recepção personalizada no Aeroporto Internacional 4 de Fevereiro com viatura executiva.",
    },
    {
      titulo: "Room Service 24 Horas",
      desc: "Carta seleccionada servida directamente na privacidade da sua suíte a qualquer hora.",
    },
    {
      titulo: "Lavandaria e Engomadoria Express",
      desc: "Recolha matinal com entrega no próprio dia e tratamento cuidado de peças delicadas.",
    },
    {
      titulo: "Estacionamento Privativo & Segurança 24h",
      desc: "Parque subterrâneo vigiado com acesso directo aos elevadores das suítes.",
    },
    {
      titulo: "Wi-Fi Dedicado de Alta Velocidade",
      desc: "Cobertura simétrica em todas as suítes, salas de reunião e zonas exteriores.",
    },
  ];

  return (
    <PublicLayout>
      <section className="bg-forest text-ivory py-16 border-b border-gold/25">
        <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 space-y-3">
          <p className="text-xs uppercase tracking-[0.24em] text-gold-light">Comodidade</p>
          <h1 className="font-display text-4xl sm:text-5xl">Serviços do Hotel</h1>
        </div>
      </section>
      <section className="py-16">
        <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 divide-y divide-charcoal/15 border-t border-b border-charcoal/15">
          {servicos.map((s) => (
            <div key={s.titulo} className="py-6 grid grid-cols-1 md:grid-cols-12 gap-4">
              <h2 className="md:col-span-5 font-display text-2xl text-charcoal">{s.titulo}</h2>
              <p className="md:col-span-7 text-sm text-charcoal-muted leading-relaxed">{s.desc}</p>
            </div>
          ))}
        </div>
      </section>
    </PublicLayout>
  );
}

export function NovidadesPage() {
  const notas = [
    {
      data: "Brevemente",
      titulo: "Abertura do Atelier do Cacau — Chocolataria",
      texto:
        "O nosso novo espaço dedicado ao cacau africano de origem única abrirá em breve no piso térreo, com provas guiadas e pastelaria fina.",
    },
    {
      data: "Todas as Sextas-feiras",
      titulo: "Noites de Robata & Jazz no Terraço",
      texto:
        "A partir das 19:30, o Kuro Sushi & Robata estende a sua carta ao terraço panorâmico com música acústica ao vivo.",
    },
    {
      data: "Época Alta",
      titulo: "Programa de Fim de Semana em Luanda Sul",
      texto:
        "Estadia de duas noites com pequeno-almoço no Restaurante Atlântico e acesso ao circuito termal do Spa.",
    },
  ];

  return (
    <PublicLayout>
      <section className="bg-forest text-ivory py-16 border-b border-gold/25">
        <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 space-y-3">
          <p className="text-xs uppercase tracking-[0.24em] text-gold-light">Agenda</p>
          <h1 className="font-display text-4xl sm:text-5xl">Novidades e Eventos</h1>
        </div>
      </section>
      <section className="py-16">
        <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 space-y-8">
          {notas.map((n) => (
            <article
              key={n.titulo}
              className="bg-ivory-paper border border-charcoal/15 p-6 sm:p-8 rounded-sm space-y-2"
            >
              <span className="text-[11px] uppercase tracking-[0.2em] text-gold-dark">{n.data}</span>
              <h2 className="font-display text-2xl text-charcoal">{n.titulo}</h2>
              <p className="text-sm text-charcoal-muted leading-relaxed">{n.texto}</p>
            </article>
          ))}
        </div>
      </section>
    </PublicLayout>
  );
}
