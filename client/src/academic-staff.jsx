import React, { useRef, useState } from 'react';
import { Brand } from './Landing51';
import { academic, useRemote } from './academic';
import { LoadState } from './academic-courses';
import { contentDefault } from './authored';
import { AccountFooter, Button, Card, Form, Metrics, Modal, NavIcon, Table, f } from './v6/ui';

const teacherNav = [
  ['overview', 'Tổng quan'], ['courses', 'Khóa học'], ['students', 'Học viên'],
  ['assignments', 'Giao bài'], ['reports', 'Báo cáo'], ['profile', 'Hồ sơ'],
];
const adminNav = [
  ['overview', 'Tổng quan'], ['users', 'Người dùng'], ['roles', 'Vai trò & quyền'],
  ['accounts', 'Hồ sơ ứng tuyển'], ['review', 'Kiểm duyệt khóa'], ['cms', 'Nội dung website'], ['reports', 'Thống kê'],
];
const status = value => ({
  InReview: 'Chờ duyệt', Approved: 'Đã duyệt', Published: 'Đã xuất bản', Draft: 'Bản nháp',
  ChangesRequested: 'Yêu cầu sửa', Active: 'Hoạt động', Completed: 'Hoàn thành',
  Pending: 'Chờ xét duyệt', Rejected: 'Từ chối', Learner: 'Học viên', Teacher: 'Giảng viên', Admin: 'Quản trị viên',
})[value] || value;
const levels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];

export function StaffPortal({ account, parts, logout, onRename }) {
  const admin = account.kind === 'Admin';
  const nav = admin ? adminNav : teacherNav;
  const tab = (admin ? parts[0] : parts[1]) || 'overview';
  const link = key => '#/' + (admin ? '' : 'teacher/') + key;
  const dashboard = useRemote(admin ? '/admin/demo' : '/teacher/demo', account.id);
  const data = dashboard.value;
  const studio = useRemote(!admin && tab === 'courses' && data?.canCreateCourses ? '/studio/courses' : null, account.id);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  const pending = useRef(false);

  async function run(path, body, after, message = 'Đã lưu thay đổi.') {
    if (pending.current) return;
    pending.current = true;
    setBusy(true); setError(''); setNotice('');
    try {
      const value = await academic(path, body, account.id);
      await after?.(value);
      setNotice(message);
      return value;
    } catch (error) { setError(error.message); }
    finally { pending.current = false; setBusy(false); }
  }

  const go = key => { location.hash = link(key); };
  let panel;
  if (tab === 'overview' || tab === 'reports') {
    const metrics = admin ? [
      ['Tài khoản', data?.accounts.length, () => go('users')], ['Phiên bản khóa', data?.courses, () => go('review')],
      ['Đã xuất bản', data?.published], ['Chờ duyệt', data?.pending, () => go('review')],
      ['Lượt ghi danh', data?.enrollments], ['Phiên tự học', data?.studySessions],
    ] : [
      ['Phiên bản khóa', data?.courseCount, () => go('courses')],
      ['Khóa đang công bố', data?.publishedCourseCount, data?.canCreateCourses ? () => go('courses') : undefined],
      ['Học viên ghi danh', data?.roster.length, () => go('students')],
      ['Đã giao', data?.assignments.length, () => go('assignments')], ['Đã hoàn thành đúng hạn', data?.completedAssignments.length],
    ];
    panel = data && <><Card title={tab === 'overview' ? 'Chào ' + account.name : 'Hoạt động trên EStudy'}>
      <Metrics items={metrics.map(([title, value, action]) => [title, value ?? '…', action])}/></Card>
      {!admin && tab === 'reports' && <Roster rows={data.roster}/>}</>;
  } else if (!admin && tab === 'courses') {
    panel = data && (data.canCreateCourses
      ? <CourseStudio remote={studio} run={run} busy={busy} error={error} courseId={parts[2]} reloadDashboard={dashboard.reload}/>
      : <Card title="Quyền soạn khóa"><p>Tài khoản hiện chưa có quyền soạn khóa học. Quản trị viên có thể cấp lại quyền.</p>
        <a className="btn" href={link('students')}>Xem học viên →</a></Card>);
  } else if (!admin && tab === 'students') {
    panel = data && <Roster rows={data.roster}/>;
  } else if (!admin && tab === 'assignments') {
    panel = data && <Assignments data={data} reload={dashboard.reload} run={run} busy={busy} error={error}/>;
  } else if (!admin && tab === 'profile') {
    panel = <Card title="Hồ sơ giảng viên"><p>{account.email}</p>
      <Form key={account.name} initial={{ name: account.name }} fields={[f('Tên hiển thị', 'name', 'text', null, true)]}
        onSave={values => run('/teacher/demo/profile', values, () => onRename?.(values.name.trim()))}/>
    </Card>;
  } else if (admin && (tab === 'users' || tab === 'roles')) {
    panel = data && <Users rows={data.accounts} roles={tab === 'roles'} reload={dashboard.reload} run={run} busy={busy}/>;
  } else if (admin && tab === 'accounts') {
    panel = data && <Applications rows={data.applications} reload={dashboard.reload} run={run} busy={busy}/>;
  } else if (admin && tab === 'review') {
    panel = <ReviewCourses account={account} reloadDashboard={dashboard.reload}/>;
  } else if (admin && tab === 'cms') {
    panel = data && <Card title="Thông báo trên website">
      <Form key={data.announcement} initial={{ announcement: data.announcement }} fields={[f('Nội dung', 'announcement', 'textarea')]}
        onSave={values => run('/admin/demo/announcement', { announcement: values.announcement || '' }, dashboard.reload, 'Đã cập nhật website.')}
        submit="Công bố thông báo"/>
    </Card>;
  } else panel = <Card title="Không tìm thấy mục"><a href={link('overview')}>Về tổng quan</a></Card>;

  return <div className="workspace v6-workspace"><aside className="ws-nav v6-nav"><Brand/>
    <small>{admin ? 'ADMIN PORTAL · V6.2' : 'TEACHER STUDIO · V6.2'}</small>
    <div className="v6-nav-items">{nav.map(([key, label]) => <a key={key} href={link(key)}
      aria-current={key === tab ? 'page' : undefined} className={key === tab ? 'active' : ''}><NavIcon id={key}/><span>{label}</span></a>)}</div>
    <AccountFooter user={account} role={admin ? 'Quản trị viên' : 'Giảng viên'} logout={logout}>
      {admin && <a href="/">← Website EStudy</a>}
    </AccountFooter>
  </aside><main className="ws-main v6-main"><header className="v6-top"><div>
    <small>{admin ? 'QUẢN TRỊ NỀN TẢNG' : 'KHÔNG GIAN GIẢNG VIÊN'}</small>
    <h1>{nav.find(([key]) => key === tab)?.[1] || 'EStudy'}</h1></div><span>Demo · UTC+7</span></header>
    <LoadState remote={dashboard}/>{error && <p role="alert" className="v6-error">{error}</p>}
    {notice && <p role="status" className="v6-notice">{notice}</p>}{panel}
  </main></div>;
}

function CourseStudio({ remote, run, busy, error, courseId, reloadDashboard }) {
  const [form, setForm] = useState(null);
  const course = remote.value?.find(row => row.id === courseId);
  const editable = course && ['Draft', 'ChangesRequested'].includes(course.status);
  const root = '/studio/courses';
  const path = root + '/' + courseId;
  const review = async () => { await remote.reload(); await reloadDashboard(); };
  const finish = async () => { await review(); setForm(null); };
  const edit = (action, values, after = finish) => run('/teacher/demo/courses/' + courseId,
    { action, revision: course.revision, ...values }, after);
  const select = id => { location.hash = '/teacher/courses/' + id; };
  const courseFields = [f('Tên khóa học', 'title', 'text', null, true), f('Tóm tắt', 'summary', 'textarea'),
    f('Mục tiêu', 'objective', 'textarea')];

  return <><LoadState remote={remote}/>
    {remote.value && !course && <Card title="Khóa học của tôi" extra={<Button primary onClick={() => setForm({ type: 'course-new' })}>+ Tạo khóa học</Button>}>
      <Table rows={remote.value} columns={[
        ['Khóa học', row => row.title], ['Trình độ', row => row.level], ['Phiên bản', row => 'v' + row.versionNumber],
        ['Trạng thái', row => status(row.status)], ['Giáo trình', row => <Button onClick={() => select(row.id)}>Mở →</Button>],
      ]}/></Card>}
    {course && <><Card title={course.title} extra={<a href="#/teacher/courses" className="btn">← Danh sách khóa</a>}>
      <p>{course.level} · {status(course.status)} · v{course.versionNumber}</p>
      {course.summary && <p>{course.summary}</p>}{course.objective && <p>{course.objective}</p>}
      {course.reviewNote && <p className="v6-error">Góp ý duyệt: {course.reviewNote}</p>}
      <div className="v6-actions">
        {editable && <><Button onClick={() => setForm({ type: 'course-edit' })}>Sửa khóa học</Button>
          <Button onClick={() => setForm({ type: 'lesson-new' })}>+ Thêm bài học</Button>
          <Button primary disabled={busy || !course.lessons.length} onClick={() => run(path + '/submit', { revision: course.revision }, review, 'Đã gửi kiểm duyệt.')}>Gửi duyệt</Button>
          {course.status === 'Draft' && <Button danger disabled={busy} onClick={() => {
            if (confirm('Xóa bản nháp này và nội dung của nó?')) edit('delete-course', {}, async () => { await finish(); location.hash = '/teacher/courses'; });
          }}>Xóa bản nháp</Button>}</>}
        {course.status === 'Published' && <Button disabled={busy} onClick={() => run(path + '/clone', { revision: course.revision },
          async value => { await finish(); select(value.id); }, 'Đã tạo bản sửa từ khóa công bố.')}>Tạo bản sửa</Button>}
      </div></Card>
      <Card title="Giáo trình">
        {!course.lessons.length && <p>Chưa có bài học. Hãy thêm bài và bài tập trước khi gửi duyệt.</p>}
        <div className="academic-list">{course.lessons.map(lesson => <details key={lesson.id}><summary>{lesson.title}</summary>
          <p>{lesson.blocks.find(block => block.type === 'Instruction')?.payload.text}</p>
          {editable && <div className="v6-actions">
            <Button onClick={() => setForm({ type: 'lesson-edit', lesson })}>Sửa bài học</Button>
            <Button onClick={() => setForm({ type: 'exercise-new', lesson })}>+ Thêm bài tập</Button>
            <Button danger disabled={busy} onClick={() => {
              if (confirm('Xóa bài học và các bài tập bên trong?')) edit('delete-lesson', { lessonId: lesson.id });
            }}>Xóa bài học</Button>
          </div>}
          {lesson.blocks.filter(block => block.exercise).map(block => <div key={block.id} className="line">
            <div><b>{block.payload.prompt}</b><small>{block.exercise.answer.expected || block.exercise.evaluatorVersion}</small></div>
            {editable && <div className="v6-actions">
              {block.schemaVersion === 'typing/1' && <Button onClick={() => setForm({ type: 'exercise-edit', lesson, block })}>Sửa bài tập</Button>}
              <Button danger disabled={busy} onClick={() => {
                if (confirm('Xóa bài tập này?')) edit('delete-exercise', { lessonId: lesson.id, blockId: block.id });
              }}>Xóa bài tập</Button></div>}
          </div>)}
        </details>)}</div>
      </Card></>}
    {form && <Modal title={{
      'course-new': 'Tạo khóa học', 'course-edit': 'Sửa khóa học', 'lesson-new': 'Thêm bài học',
      'lesson-edit': 'Sửa bài học', 'exercise-new': 'Thêm bài tập gõ câu', 'exercise-edit': 'Sửa bài tập gõ câu',
    }[form.type]} close={() => setForm(null)}>
      {error && <p role="alert" className="v6-error">{error}</p>}
      {form.type.startsWith('course') ? <Form initial={form.type === 'course-new' ? { level: 'A1' } : course}
        fields={form.type === 'course-new' ? [...courseFields, f('Trình độ', 'level', 'select', levels, true)] : courseFields}
        onSave={({ title, level, summary, objective }) => form.type === 'course-new'
          ? run(root, { title, level, summary, objective }, async value => { await finish(); select(value.id); })
          : edit('edit-course', { title, summary, objective })}/>
        : form.type.startsWith('lesson') ? <Form initial={form.lesson && {
          title: form.lesson.title, instruction: form.lesson.blocks.find(block => block.type === 'Instruction')?.payload.text,
        }} fields={[f('Tên bài học', 'title', 'text', null, true), f('Hướng dẫn', 'instruction', 'textarea', null, true)]}
          onSave={values => run(path + '/lessons' + (form.lesson ? '/' + form.lesson.id + '/edit' : ''),
            { ...values, revision: course.revision }, finish)}/>
          : <Form initial={form.block && { prompt: form.block.payload.prompt, answer: form.block.exercise.answer.expected }}
            fields={[f('Đề bài', 'prompt', 'textarea', null, true), f('Câu tiếng Anh tham chiếu', 'answer', 'textarea', null, true)]}
            onSave={values => form.block
              ? edit('edit-exercise', { ...values, lessonId: form.lesson.id, blockId: form.block.id })
              : run(path + '/lessons/' + form.lesson.id + '/exercises', { revision: course.revision,
                type: 'typing', prompt: { prompt: values.prompt }, answer: { expected: values.answer }, required: true, maxPoints: 1 }, finish)}/>}
    </Modal>}
  </>;
}

function Roster({ rows }) {
  return <Card title="Danh sách học viên">
    <Table rows={rows} columns={[
      ['Học viên', row => row.name], ['Khóa học', row => row.courseTitle], ['Trạng thái', row => status(row.status)],
      ['Phiên khóa đã hoàn thành', row => row.completed],
    ]}/></Card>;
}

function Assignments({ data, reload, run, busy, error }) {
  const [edit, setEdit] = useState(false);
  const recipients = data.roster.filter(row => row.status === 'Active');
  return <Card title="Bài tập đã giao" extra={<Button primary onClick={() => setEdit(true)} disabled={busy || !recipients.length}>+ Giao bài</Button>}>
    <Table rows={data.assignments} columns={[
      ['Bài tập', row => row.title], ['Học viên', row => recipients.find(r => r.learnerId === row.learnerId)?.name || 'Học viên'],
      ['Hạn', row => new Date(row.dueAt).toLocaleString('vi-VN')],
      ['Kết quả', row => data.completedAssignments.includes(row.id) ? 'Hoàn thành đúng hạn' : 'Chưa hoàn thành đúng hạn'],
    ]}/>
    {edit && <Modal title="Giao bài học tự luyện" close={() => setEdit(false)}>
      {error && <p role="alert" className="v6-error">{error}</p>}
      <Form fields={[f('Người nhận', 'recipient', 'select', recipients.map((r, i) => ({ value: String(i), title: r.name + ' · ' + r.courseTitle })), true),
        f('Tiêu đề', 'title', 'text', null, true), f('Hướng dẫn', 'instructions', 'textarea', null, true),
        f('Bài tự học', 'activityId', 'select', contentDefault.plan.map(row => ({ value: row[2], title: row[1] })), true),
        f('Hạn (giờ Việt Nam)', 'dueAt', 'datetime-local', null, true)]}
        onSave={({ recipient, ...values }) => {
          const own = recipients[Number(recipient)];
          run('/teacher/demo/assignments', { ...values, learnerId: own.learnerId, courseVersionId: own.versionId,
            requestId: crypto.randomUUID() }, async () => { await reload(); setEdit(false); });
        }} submit="Giao bài"/>
    </Modal>}
  </Card>;
}

function Users({ rows, reload, run, roles, busy }) {
  const people = roles ? rows.filter(row => row.kind !== 'Learner') : rows;
  return <Card title={roles ? 'Vai trò tài khoản' : 'Tài khoản demo'}><Table rows={people}
    filterKey={row => row.kind} filterTitle="Vai trò" filterOptions={['Learner', 'Teacher', 'Admin'].map(value => ({ value, title: status(value) }))}
    columns={[
      ['Tên', row => row.name], ['Email', row => row.email], ['Vai trò', row => status(row.kind)],
      ['Trạng thái', row => row.isSuspended ? 'Đã khóa' : 'Hoạt động'],
      ...(roles ? [['Quyền soạn khóa', row => row.kind === 'Teacher' ? (row.canCreateCourses ? 'Đã cấp' : 'Chưa cấp') : '—']] : []),
      ['Thao tác', row => roles
        ? row.kind === 'Teacher' && <Button disabled={busy} onClick={() => run('/admin/demo/users/' + row.id + '/role',
          { canCreateCourses: !row.canCreateCourses }, reload,
          (row.canCreateCourses ? 'Đã thu' : 'Đã cấp') + ' quyền soạn khóa. Giáo viên cần đăng nhập lại.')}>
          {row.canCreateCourses ? 'Thu quyền soạn khóa' : 'Cấp quyền soạn khóa'}</Button>
        : row.kind !== 'Admin' && <Button disabled={busy} danger={!row.isSuspended} onClick={() => {
          const reason = prompt(row.isSuspended ? 'Lý do mở khóa' : 'Lý do khóa tài khoản');
          if (reason?.trim()) run('/admin/demo/users/' + row.id + '/suspension',
            { reason, revision: row.revision, suspend: !row.isSuspended }, reload);
        }}>{row.isSuspended ? 'Mở khóa' : 'Khóa'}</Button>],
    ]}/></Card>;
}

function Applications({ rows, reload, run, busy }) {
  return <Card title="Hồ sơ ứng tuyển giảng viên">
    <div className="academic-list">{rows.map(row => <details key={row.id}><summary>{row.name} · {status(row.status)}</summary>
      <p>{row.bio}</p><p>{row.teachingExperience}</p><p>{row.motivation}</p><p>{row.qualificationSummary}</p>
      {row.decisionReason && <p>{row.decisionReason}</p>}
      {row.status === 'Pending' && <div className="v6-actions">
        <Button primary disabled={busy} onClick={() => run('/admin/demo/applications/' + row.id,
          { revision: row.revision, approve: true }, reload, 'Đã duyệt hồ sơ.')}>Duyệt hồ sơ</Button>
        <Button danger disabled={busy} onClick={() => {
          const reason = prompt('Lý do từ chối');
          if (reason?.trim()) run('/admin/demo/applications/' + row.id, { revision: row.revision, approve: false, reason }, reload);
        }}>Từ chối</Button>
      </div>}
    </details>)}</div>{!rows.length && <p>Chưa có hồ sơ.</p>}
    <p className="muted">Luồng demo lưu quyết định xét hồ sơ. Kích hoạt tài khoản giảng viên mới dùng luồng V3 riêng.</p>
  </Card>;
}

function ReviewCourses({ account, reloadDashboard }) {
  const queue = useRemote('/admin/courses/queue', account.id);
  const published = useRemote('/admin/courses/published', account.id);
  const [selected, setSelected] = useState(null);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  const [takedown, setTakedown] = useState(null);
  const [takedownError, setTakedownError] = useState('');
  const [takedownNotice, setTakedownNotice] = useState('');
  const base = selected && '/admin/courses/' + selected.courseVersionId;
  const details = useRemote(base && base + '/review-detail?' + new URLSearchParams({
    revision: selected.revision, ...(selected.reviewRequestId ? { requestId: selected.reviewRequestId } : {}),
  }), account.id);

  async function decide(action, note) {
    if (busy || !details.value) return;
    setBusy(true); setError(''); setNotice('');
    try {
      const payload = { revision: selected.revision, reviewRequestId: selected.reviewRequestId };
      if (action === 'publish') payload.expectedActiveVersionId = details.value.activePublicationVersionId;
      if (action === 'return') payload.note = note;
      await academic(base + '/' + action, payload);
      setSelected(null);
      await queue.reload();
      await published.reload();
      await reloadDashboard();
      setNotice({ publish: 'Đã xuất bản khóa học.', return: 'Đã trả bản sửa.', approve: 'Đã duyệt khóa học.' }[action]);
    } catch (error) { setError(error.message); }
    finally { setBusy(false); }
  }

  async function moderate(event) {
    event.preventDefault();
    if (busy || !takedown?.reason.trim()) return;
    setBusy(true); setTakedownError('');
    try {
      await academic('/admin/courses/' + takedown.row.id + '/takedown', {
        expectedAccountId: account.id, revision: takedown.row.revision,
        reason: takedown.reason.trim(), requestKey: takedown.requestKey,
      });
      setTakedown(null);
      setTakedownNotice('Đã ẩn phiên bản khóa học.');
      await published.reload();
      await reloadDashboard();
    } catch (error) { setTakedownError(error.message); }
    finally { setBusy(false); }
  }

  return <><Card title="Hàng chờ kiểm duyệt"><LoadState remote={queue}/>
    {error && <p role="alert" className="v6-error">{error}</p>}{notice && <p role="status" className="v6-notice">{notice}</p>}
    {queue.value && <Table rows={queue.value.items.map(row => ({ ...row, id: row.courseVersionId }))} columns={[
      ['Khóa học', row => row.title], ['Trạng thái', row => status(row.status)],
      ['Phiên bản', row => 'v' + row.versionNumber], ['Thao tác', row => <Button onClick={() => setSelected(row)}>Xem hồ sơ</Button>],
    ]}/>}</Card>
    <Card title="Khóa đã xuất bản"><LoadState remote={published}/>
      {takedownError && !takedown && <p role="alert" className="v6-error">{takedownError}</p>}
      {takedownNotice && <p role="status" className="v6-notice">{takedownNotice}</p>}
      {published.value && <Table rows={published.value.items || []} columns={[
        ['Khóa học', row => row.title], ['Phiên bản', row => 'v' + row.number],
        ['Trạng thái', row => row.isBlocked ? 'Đã ẩn' : 'Chưa bị ẩn'],
        ['Kiểm duyệt', row => !row.isBlocked && <Button danger disabled={busy} onClick={() => {
          setTakedownError(''); setTakedownNotice('');
          setTakedown({ row, reason: '', requestKey: crypto.randomUUID() });
        }}>Ẩn khóa</Button>],
      ]}/>}</Card>
    {takedown && <Modal title={'Ẩn ' + takedown.row.title + ' · v' + takedown.row.number}
      close={() => { if (!busy) setTakedown(null); }}>
      <p>Phiên bản sẽ bị ẩn khỏi danh mục và ngừng truy cập. Kết quả đã lưu vẫn có trong lịch sử.</p>
      <form className="academic-form" onSubmit={moderate}>
        <label>Lý do<textarea value={takedown.reason} required maxLength={1000} disabled={busy}
          onChange={event => setTakedown({ ...takedown, reason: event.target.value })}/></label>
        {takedownError && <p role="alert" className="v6-error">{takedownError}</p>}
        <div className="v6-actions">
          <Button type="submit" danger disabled={busy || !takedown.reason.trim()}>Xác nhận ẩn khóa</Button>
          <Button disabled={busy} onClick={() => { setTakedown(null); setTakedownError(''); }}>Hủy</Button>
        </div>
      </form>
    </Modal>}
    {selected && <Modal title={selected.title} close={() => { if (!busy) setSelected(null); }}>
      <LoadState remote={details}/>{error && <p role="alert" className="v6-error">{error}</p>}
      {details.value && <><p>{details.value.content.summary}</p>
        <div className="academic-list">{details.value.content.lessons.map(lesson => <details key={lesson.id}><summary>{lesson.title}</summary>
          {lesson.blocks.map(block => <p key={block.id}>{block.payload.text || block.payload.prompt}</p>)}</details>)}</div>
        <div className="v6-actions">{selected.status === 'InReview' ? <>
          <Button primary disabled={busy} onClick={() => decide('approve')}>Duyệt khóa học</Button>
          <Button disabled={busy} onClick={() => { const note = prompt('Góp ý chỉnh sửa'); if (note?.trim()) decide('return', note); }}>Yêu cầu sửa</Button>
        </> : <Button primary disabled={busy} onClick={() => decide('publish')}>Xuất bản khóa học</Button>}</div>
      </>}
    </Modal>}
  </>;
}
